using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Windows;
using Tarboosh.TabbedWorkspace;
using Tarboosh.TabbedWorkspace.Models;

namespace Tarboosh.UI;

/// <summary>
/// Coordinates WPF floating hosts for logical workspace windows. Core remains unaware of WPF.
/// </summary>
public sealed class FloatingWindowManager
{
    private static readonly object PrimaryOwnershipSync = new();
    private static readonly ConditionalWeakTable<WorkspaceManager, PrimaryOwnershipRegistration> PrimaryOwnerships = new();

    private readonly WorkspaceManager _workspace;
    private readonly Func<WorkspaceWindow, Window> _windowFactory;
    private readonly Dictionary<string, Window> _windows = new(StringComparer.Ordinal);
    private readonly HashSet<string> _floatingWindowIds = new(StringComparer.Ordinal);
    private readonly HashSet<string> _windowsClosing = new(StringComparer.Ordinal);
    private readonly Dictionary<string, int> _dragHoldCounts = new(StringComparer.Ordinal);
    private readonly Dictionary<string, WorkspaceWindowPlacementTracker> _placementTrackers = new(StringComparer.Ordinal);
    private bool _isShuttingDown;
    private int _emptyFloatingWindowClosureDeferrals;

    public FloatingWindowManager(
        WorkspaceManager workspace,
        Func<WorkspaceWindow, Window> windowFactory)
    {
        _workspace = workspace ?? throw new ArgumentNullException(nameof(workspace));
        _windowFactory = windowFactory ?? throw new ArgumentNullException(nameof(windowFactory));
    }

    public WorkspaceManager Workspace => _workspace;
    public string? PrimaryWindowId { get; private set; }
    public IReadOnlyDictionary<string, Window> Windows => _windows;

    public event EventHandler<WorkspaceWindow>? FloatingWindowCreated;
    public event EventHandler<WorkspaceWindow>? FloatingWindowClosed;

    internal void ReservePrimaryOwnership()
    {
        lock (PrimaryOwnershipSync)
        {
            if (PrimaryOwnerships.TryGetValue(_workspace, out var registration))
            {
                if (!ReferenceEquals(registration.Owner, this))
                    throw new InvalidOperationException(
                        "A WorkspaceManager can be owned by exactly one primary workspace host. Use a separate WorkspaceManager for each independent primary window.");

                return;
            }

            PrimaryOwnerships.Add(_workspace, new PrimaryOwnershipRegistration(this));
        }
    }

    internal void ReleasePrimaryOwnership()
    {
        lock (PrimaryOwnershipSync)
        {
            if (PrimaryOwnerships.TryGetValue(_workspace, out var registration) &&
                ReferenceEquals(registration.Owner, this))
                PrimaryOwnerships.Remove(_workspace);

        }
    }

    private sealed record PrimaryOwnershipRegistration(FloatingWindowManager Owner);

    /// <summary>Associates the application's primary WPF window with an existing logical workspace window.</summary>
    public void RegisterPrimaryWindow(string workspaceWindowId, Window window)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(workspaceWindowId);
        ArgumentNullException.ThrowIfNull(window);
        if (_workspace.Windows.All(item => !string.Equals(item.Id, workspaceWindowId, StringComparison.Ordinal)))
            throw new ArgumentException("The logical workspace window is not registered.", nameof(workspaceWindowId));
        if (PrimaryWindowId is not null)
            throw new InvalidOperationException("A primary workspace window is already registered.");
        if (_windows.ContainsKey(workspaceWindowId))
            throw new InvalidOperationException("A WPF host is already registered for this workspace window.");

        ReservePrimaryOwnership();
        try
        {
            PrimaryWindowId = workspaceWindowId;
            _windows.Add(workspaceWindowId, window);
            _placementTrackers[workspaceWindowId] = new WorkspaceWindowPlacementTracker(
                window,
                _workspace.Windows.Single(item => string.Equals(item.Id, workspaceWindowId, StringComparison.Ordinal)));
        }
        catch
        {
            _windows.Remove(workspaceWindowId);
            PrimaryWindowId = null;
            ReleasePrimaryOwnership();
            throw;
        }
    }

    public Window? GetWindow(string workspaceWindowId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(workspaceWindowId);
        return _windows.TryGetValue(workspaceWindowId, out var window) ? window : null;
    }

    internal bool ShouldMoveFloatingHostWithSingleTab(string workspaceWindowId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(workspaceWindowId);

        if (string.Equals(workspaceWindowId, PrimaryWindowId, StringComparison.Ordinal) ||
            !_floatingWindowIds.Contains(workspaceWindowId) ||
            !_windows.ContainsKey(workspaceWindowId))
            return false;

        var logicalWindow = _workspace.Windows.FirstOrDefault(item =>
            string.Equals(item.Id, workspaceWindowId, StringComparison.Ordinal));
        return logicalWindow?.TabManager.Tabs.Count == 1;
    }
 
    /// <summary>
    /// Keeps an existing floating host alive while a drag session temporarily transfers
    /// its final tab elsewhere. Dispose the returned lease after commit or rollback.
    /// </summary>
    public IDisposable AcquireDragHold(string workspaceWindowId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(workspaceWindowId);
        if (!_floatingWindowIds.Contains(workspaceWindowId) ||
            !_windows.ContainsKey(workspaceWindowId))
            return EmptyDisposable.Instance;

        _dragHoldCounts.TryGetValue(workspaceWindowId, out var count);
        _dragHoldCounts[workspaceWindowId] = count + 1;
        return new DragHoldLease(this, workspaceWindowId);
    }

    internal IDisposable DeferEmptyFloatingWindowClosure()
    {
        _emptyFloatingWindowClosureDeferrals++;
        return new EmptyFloatingWindowClosureDeferral(this);
    }

    private void ReleaseEmptyFloatingWindowClosureDeferral()
    {
        if (Interlocked.Decrement(ref _emptyFloatingWindowClosureDeferrals) != 0)
            return;

        ReconcileEmptyFloatingWindows();
    }

    private void ReconcileEmptyFloatingWindows()
    {
        if (_isShuttingDown)
            return;

        foreach (var logicalWindow in _workspace.Windows.ToArray())
        {
            if (string.Equals(logicalWindow.Id, PrimaryWindowId, StringComparison.Ordinal) ||
                !_floatingWindowIds.Contains(logicalWindow.Id) ||
                _windowsClosing.Contains(logicalWindow.Id) ||
                _dragHoldCounts.ContainsKey(logicalWindow.Id) ||
                logicalWindow.TabManager.Tabs.Count != 0)
                continue;

            if (_windows.TryGetValue(logicalWindow.Id, out var window))
                window.Close();
        }
    }

    private sealed class EmptyFloatingWindowClosureDeferral : IDisposable
    {
        private FloatingWindowManager? _owner;

        public EmptyFloatingWindowClosureDeferral(FloatingWindowManager owner) => _owner = owner;

        public void Dispose() =>
            Interlocked.Exchange(ref _owner, null)?.ReleaseEmptyFloatingWindowClosureDeferral();
    }

    private void ReleaseDragHold(string workspaceWindowId)
    {
        if (!_dragHoldCounts.TryGetValue(workspaceWindowId, out var count))
            return;

        if (count > 1)
        {
            _dragHoldCounts[workspaceWindowId] = count - 1;
            return;
        }

        _dragHoldCounts.Remove(workspaceWindowId);
        if (_isShuttingDown)
            return;

        var logicalWindow = _workspace.Windows.FirstOrDefault(item =>
            string.Equals(item.Id, workspaceWindowId, StringComparison.Ordinal));
        if (logicalWindow is not null && logicalWindow.TabManager.Tabs.Count == 0 &&
            _windows.TryGetValue(workspaceWindowId, out var host))
            host.Close();
    }

    private sealed class DragHoldLease : IDisposable
    {
        private FloatingWindowManager? _owner;
        private readonly string _workspaceWindowId;

        public DragHoldLease(FloatingWindowManager owner, string workspaceWindowId)
        {
            _owner = owner;
            _workspaceWindowId = workspaceWindowId;
        }

        public void Dispose() =>
            Interlocked.Exchange(ref _owner, null)?.ReleaseDragHold(_workspaceWindowId);
    }

    private sealed class EmptyDisposable : IDisposable
    {
        public static EmptyDisposable Instance { get; } = new();
        public void Dispose() { }
    }

    /// <summary>
    /// Moves a tab into a newly-created floating WPF window. When supplied, <paramref name="screenPosition"/>
    /// is the window's top-left position in WPF device-independent screen coordinates (DIPs).
    /// The new logical window is removed again if host creation or transfer fails, so the source tab
    /// remains owned by its source.
    /// </summary>
    public Window TearOffTab(string sourceWindowId, string tabId, Point? screenPosition = null, bool activate = true, bool ownedBySource = true)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceWindowId);
        ArgumentException.ThrowIfNullOrWhiteSpace(tabId);
        if (_isShuttingDown)
            throw new InvalidOperationException("The floating window manager is shutting down.");
        if (PrimaryWindowId is null)
            throw new InvalidOperationException("Register a primary workspace window before tearing off tabs.");
        if (_workspace.Windows.All(item => !string.Equals(item.Id, sourceWindowId, StringComparison.Ordinal)))
            throw new ArgumentException("The source logical window is not registered.", nameof(sourceWindowId));

        var source = _workspace.Windows.Single(item => string.Equals(item.Id, sourceWindowId, StringComparison.Ordinal));
        if (source.TabManager.Tabs.All(tab => !string.Equals(tab.Id, tabId, StringComparison.Ordinal)))
            throw new ArgumentException("The tab does not belong to the source workspace window.", nameof(tabId));

        var logicalWindow = _workspace.CreateWindow(activate: true);
        Window? floatingWindow = null;
        try
        {
            floatingWindow = _windowFactory(logicalWindow)
                ?? throw new InvalidOperationException("The floating window factory returned null.");

            if (_windows.TryGetValue(sourceWindowId, out var sourceHost))
                InheritFloatingWindowPresentation(sourceHost, floatingWindow);

            if (!_workspace.TransferTab(sourceWindowId, logicalWindow.Id, tabId))
                throw new InvalidOperationException("The tab could not be transferred to the floating workspace.");

            RegisterFloatingWindow(logicalWindow, floatingWindow);
            if (ownedBySource && _windows.TryGetValue(sourceWindowId, out var owner) &&
                !ReferenceEquals(owner, floatingWindow) && owner.IsVisible)
                floatingWindow.Owner = owner;

            if (screenPosition is { } position)
            {
                floatingWindow.WindowStartupLocation = WindowStartupLocation.Manual;
                floatingWindow.Left = position.X;
                floatingWindow.Top = position.Y;
            }

            floatingWindow.ShowActivated = activate;
            floatingWindow.Show();
            if (activate)
                floatingWindow.Activate();
            return floatingWindow;
        }
        catch
        {
            if (_windows.ContainsKey(logicalWindow.Id))
            {
                DetachFloatingWindowHandlers(floatingWindow!);
                _windows.Remove(logicalWindow.Id);
                _floatingWindowIds.Remove(logicalWindow.Id);
            }

            if (logicalWindow.TabManager.Tabs.Any(tab => string.Equals(tab.Id, tabId, StringComparison.Ordinal)))
                _workspace.TransferTab(logicalWindow.Id, sourceWindowId, tabId);

            if (floatingWindow is not null)
                floatingWindow.Close();
            _workspace.RemoveWindow(logicalWindow.Id);
            throw;
        }
    }

    /// <summary>Moves one tab from a floating workspace window back to the primary workspace.</summary>
    public bool ReattachTab(string sourceWindowId, string tabId, bool activate = true)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceWindowId);
        ArgumentException.ThrowIfNullOrWhiteSpace(tabId);
        if (PrimaryWindowId is null ||
            string.Equals(sourceWindowId, PrimaryWindowId, StringComparison.Ordinal))
            return false;

        var source = _workspace.Windows.FirstOrDefault(item =>
            string.Equals(item.Id, sourceWindowId, StringComparison.Ordinal));
        if (source is null || source.TabManager.Tabs.All(tab =>
                !string.Equals(tab.Id, tabId, StringComparison.Ordinal)))
            return false;

        if (!_workspace.TransferTab(sourceWindowId, PrimaryWindowId, tabId, activate: activate))
            return false;

        // The TabRemoved observer closes the host when this was its final tab.
        return true;
    }

    /// <summary>Shuts down floating hosts and releases primary ownership; call when the primary host is closing or this coordinator is being permanently replaced.</summary>
    public void Shutdown()
    {
        if (_isShuttingDown)
            return;

        _isShuttingDown = true;
        try
        {
            _dragHoldCounts.Clear();
            foreach (var id in _floatingWindowIds.ToArray())
            {
                if (!_windows.TryGetValue(id, out var window))
                    continue;

                ReattachAllTabs(id);
                DetachFloatingWindowHandlers(window);
                _windows.Remove(id);
                _floatingWindowIds.Remove(id);
                window.Close();
                var logicalWindow = _workspace.Windows.FirstOrDefault(item =>
                    string.Equals(item.Id, id, StringComparison.Ordinal));
                if (logicalWindow is not null && logicalWindow.TabManager.Tabs.Count == 0)
                    _workspace.RemoveWindow(id);
            }

            if (PrimaryWindowId is { } primaryId &&
                _placementTrackers.Remove(primaryId, out var primaryTracker))
                primaryTracker.Dispose();

            ReleasePrimaryOwnership();
        }
        catch
        {
            // A failed shutdown is retryable. Keep primary ownership while this coordinator
            // is still attached, and allow a later call to finish the remaining cleanup.
            _isShuttingDown = false;
            throw;
        }
    }

    private static void InheritFloatingWindowPresentation(Window source, Window floating)
    {
        floating.FlowDirection = source.FlowDirection;

        // Respect each dimension independently when a factory explicitly configured it.
        // Otherwise, carry the source's rendered size into the detached host and keep it
        // within the desktop work area so a tear-off cannot create an off-screen window.
        var workArea = SystemParameters.WorkArea;
        if (double.IsNaN(floating.Width))
            floating.Width = Math.Clamp(source.ActualWidth, 1d, Math.Max(1d, workArea.Width));
        if (double.IsNaN(floating.Height))
            floating.Height = Math.Clamp(source.ActualHeight, 1d, Math.Max(1d, workArea.Height));
    }

    private void RegisterFloatingWindow(WorkspaceWindow logicalWindow, Window window)
    {
        if (_windows.ContainsKey(logicalWindow.Id))
            throw new InvalidOperationException("A WPF host is already registered for this workspace window.");

        _windows.Add(logicalWindow.Id, window);
        _floatingWindowIds.Add(logicalWindow.Id);
        _placementTrackers[logicalWindow.Id] = new WorkspaceWindowPlacementTracker(window, logicalWindow);
        logicalWindow.TabManager.TabRemoved += OnFloatingTabRemoved;
        window.Closing += OnFloatingWindowClosing;
        window.Closed += OnFloatingWindowClosed;
        FloatingWindowCreated?.Invoke(this, logicalWindow);
    }

    private void OnFloatingWindowClosing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        if (_isShuttingDown || sender is not Window window)
            return;

        var id = FindWindowId(window);
        if (id is null)
        {
            e.Cancel = true;
            return;
        }

        _windowsClosing.Add(id);
        if (!ReattachAllTabs(id))
        {
            _windowsClosing.Remove(id);
            e.Cancel = true;
        }
    }

    private void OnFloatingWindowClosed(object? sender, EventArgs e)
    {
        if (sender is not Window window)
            return;

        var id = FindWindowId(window);
        if (id is null)
            return;

        DetachFloatingWindowHandlers(window);
        _windowsClosing.Remove(id);
        _windows.Remove(id);
        _floatingWindowIds.Remove(id);

        var logicalWindow = _workspace.Windows.FirstOrDefault(item =>
            string.Equals(item.Id, id, StringComparison.Ordinal));
        if (logicalWindow is not null && logicalWindow.TabManager.Tabs.Count == 0)
        {
            _workspace.RemoveWindow(id);
            FloatingWindowClosed?.Invoke(this, logicalWindow);
        }
    }

    private void OnFloatingTabRemoved(object? sender, WorkspaceTab tab)
    {
        if (_isShuttingDown || _emptyFloatingWindowClosureDeferrals > 0 ||
            sender is not TabManager tabManager || tabManager.Tabs.Count != 0)
            return;

        var logicalWindow = _workspace.Windows.FirstOrDefault(item =>
            ReferenceEquals(item.TabManager, tabManager));
        if (logicalWindow is null || _windowsClosing.Contains(logicalWindow.Id) ||
            _dragHoldCounts.ContainsKey(logicalWindow.Id))
            return;

        if (_windows.TryGetValue(logicalWindow.Id, out var window))
            window.Close();
    }

    private bool ReattachAllTabs(string floatingWindowId)
    {
        if (PrimaryWindowId is null)
            return false;

        var floating = _workspace.Windows.FirstOrDefault(item =>
            string.Equals(item.Id, floatingWindowId, StringComparison.Ordinal));
        var primary = _workspace.Windows.FirstOrDefault(item =>
            string.Equals(item.Id, PrimaryWindowId, StringComparison.Ordinal));
        if (floating is null || primary is null)
            return false;

        if (floating.TabManager.Tabs.Any(tab =>
                primary.TabManager.Tabs.Any(existing => string.Equals(existing.Id, tab.Id, StringComparison.Ordinal))))
            return false;

        foreach (var tab in floating.TabManager.Tabs.ToArray())
        {
            if (!_workspace.TransferTab(floatingWindowId, PrimaryWindowId, tab.Id, activate: false))
                return false;
        }

        if (primary.TabManager.ActiveTab is null && primary.TabManager.Tabs.Count > 0)
            primary.TabManager.Activate(primary.TabManager.Tabs[0].Id);

        return floating.TabManager.Tabs.Count == 0;
    }

    private string? FindWindowId(Window window) =>
        _windows.FirstOrDefault(pair => ReferenceEquals(pair.Value, window)).Key;

    private void DetachFloatingWindowHandlers(Window window)
    {
        var id = FindWindowId(window);
        var logicalWindow = id is null ? null : _workspace.Windows.FirstOrDefault(item =>
            string.Equals(item.Id, id, StringComparison.Ordinal));
        if (logicalWindow is not null)
            logicalWindow.TabManager.TabRemoved -= OnFloatingTabRemoved;
        if (id is not null && _placementTrackers.Remove(id, out var tracker))
            tracker.Dispose();

        window.Closing -= OnFloatingWindowClosing;
        window.Closed -= OnFloatingWindowClosed;
    }
}
