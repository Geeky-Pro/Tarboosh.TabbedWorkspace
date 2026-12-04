using System.ComponentModel;
using Tarboosh.TabbedWorkspace.Models;

namespace Tarboosh.TabbedWorkspace.Persistence;

/// <summary>Debounces workspace layout changes and persists immutable JSON snapshots.</summary>
public sealed class WorkspaceLayoutAutoSave : IAsyncDisposable
{
    private readonly object _sync = new();
    private readonly WorkspaceManager _workspace;
    private readonly WorkspaceLayoutFileStore _store;
    private readonly string _filePath;
    private readonly TimeSpan _debounceDelay;
    private CancellationTokenSource? _pendingCancellation;
    private Task _pendingSave = Task.CompletedTask;
    private bool _disposed;

    public WorkspaceLayoutAutoSave(
        WorkspaceManager workspace,
        string filePath,
        TimeSpan? debounceDelay = null,
        WorkspaceLayoutFileStore? store = null)
    {
        _workspace = workspace ?? throw new ArgumentNullException(nameof(workspace));
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        _filePath = filePath;
        _debounceDelay = debounceDelay ?? TimeSpan.FromMilliseconds(500);
        if (_debounceDelay < TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(debounceDelay));
        _store = store ?? new WorkspaceLayoutFileStore();

        _workspace.WindowAdded += OnWindowAdded;
        _workspace.WindowRemoved += OnWindowRemoved;
        _workspace.ActiveWindowChanged += OnLayoutChanged;
        foreach (var window in _workspace.Windows)
            Subscribe(window);
    }

    public event EventHandler? Saved;
    public event EventHandler<WorkspaceLayoutSaveFailedEventArgs>? SaveFailed;

    /// <summary>Immediately saves the latest layout, canceling any pending debounce.</summary>
    public async Task FlushAsync(CancellationToken cancellationToken = default)
    {
        var json = WorkspaceLayoutSerializer.Serialize(_workspace);
        Task pending;
        lock (_sync)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            _pendingCancellation?.Cancel();
            pending = _pendingSave;
        }

        await pending.ConfigureAwait(false);
        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            await _store.SaveJsonAsync(_filePath, json, cancellationToken).ConfigureAwait(false);
            RaiseSaved();
        }
        catch (Exception exception)
        {
            RaiseSaveFailed(exception);
            throw;
        }
    }

    public async ValueTask DisposeAsync()
    {
        Task pending;
        lock (_sync)
        {
            if (_disposed)
                return;

            _disposed = true;
            _pendingCancellation?.Cancel();
            pending = _pendingSave;
        }

        _workspace.WindowAdded -= OnWindowAdded;
        _workspace.WindowRemoved -= OnWindowRemoved;
        _workspace.ActiveWindowChanged -= OnLayoutChanged;
        foreach (var window in _workspace.Windows)
            Unsubscribe(window);

        await pending.ConfigureAwait(false);
    }

    private void OnWindowAdded(object? sender, WorkspaceWindow window)
    {
        Subscribe(window);
        ScheduleSnapshot();
    }

    private void OnWindowRemoved(object? sender, WorkspaceWindow window)
    {
        Unsubscribe(window);
        ScheduleSnapshot();
    }

    private void OnTabAdded(object? sender, WorkspaceTab tab)
    {
        tab.PropertyChanged += OnTabPropertyChanged;
        ScheduleSnapshot();
    }

    private void OnTabRemoved(object? sender, WorkspaceTab tab)
    {
        tab.PropertyChanged -= OnTabPropertyChanged;
        ScheduleSnapshot();
    }

    private void OnTabPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(WorkspaceTab.Title) or
            nameof(WorkspaceTab.IsPinned) or
            nameof(WorkspaceTab.CanClose))
            ScheduleSnapshot();
    }
    private void OnActiveTabChanged(object? sender, WorkspaceTab? tab) => ScheduleSnapshot();
    private void OnTabOrderChanged(object? sender, EventArgs e) => ScheduleSnapshot();
    private void OnPlacementChanged(object? sender, EventArgs e) => ScheduleSnapshot();
    private void OnLayoutChanged(object? sender, WorkspaceWindow? window) => ScheduleSnapshot();

    private void Subscribe(WorkspaceWindow window)
    {
        window.TabManager.TabAdded += OnTabAdded;
        window.TabManager.TabRemoved += OnTabRemoved;
        foreach (var tab in window.TabManager.Tabs)
            tab.PropertyChanged += OnTabPropertyChanged;
        window.TabManager.ActiveTabChanged += OnActiveTabChanged;
        window.TabManager.TabOrderChanged += OnTabOrderChanged;
        window.PlacementChanged += OnPlacementChanged;
    }

    private void Unsubscribe(WorkspaceWindow window)
    {
        window.TabManager.TabAdded -= OnTabAdded;
        window.TabManager.TabRemoved -= OnTabRemoved;
        foreach (var tab in window.TabManager.Tabs)
            tab.PropertyChanged -= OnTabPropertyChanged;
        window.TabManager.ActiveTabChanged -= OnActiveTabChanged;
        window.TabManager.TabOrderChanged -= OnTabOrderChanged;
        window.PlacementChanged -= OnPlacementChanged;
    }

    private void ScheduleSnapshot()
    {
        string json;
        try
        {
            json = WorkspaceLayoutSerializer.Serialize(_workspace);
        }
        catch (Exception exception)
        {
            RaiseSaveFailed(exception);
            return;
        }

        lock (_sync)
        {
            if (_disposed)
                return;

            _pendingCancellation?.Cancel();
            var cancellation = new CancellationTokenSource();
            _pendingCancellation = cancellation;
            _pendingSave = SaveAfterDelayAsync(json, cancellation);
        }
    }

    private async Task SaveAfterDelayAsync(string json, CancellationTokenSource cancellation)
    {
        try
        {
            await Task.Delay(_debounceDelay, cancellation.Token).ConfigureAwait(false);
            await _store.SaveJsonAsync(_filePath, json, cancellation.Token).ConfigureAwait(false);
            RaiseSaved();
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            RaiseSaveFailed(exception);
        }
        finally
        {
            lock (_sync)
            {
                if (ReferenceEquals(_pendingCancellation, cancellation))
                    _pendingCancellation = null;
            }
            cancellation.Dispose();
        }
    }

    private void RaiseSaved()
    {
        try { Saved?.Invoke(this, EventArgs.Empty); }
        catch { /* Observer failures must not break workspace mutations or background saves. */ }
    }

    private void RaiseSaveFailed(Exception exception)
    {
        try { SaveFailed?.Invoke(this, new WorkspaceLayoutSaveFailedEventArgs(exception)); }
        catch { /* Observer failures must not become unobserved background task failures. */ }
    }
}
