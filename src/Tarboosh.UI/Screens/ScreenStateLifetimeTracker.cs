using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using Tarboosh.TabbedWorkspace;
using Tarboosh.TabbedWorkspace.Events;
using Tarboosh.TabbedWorkspace.Models;

namespace Tarboosh.UI;

internal enum ScreenStateSource
{
    StateFactory,
    Parameters,
    RestoreState
}

/// <summary>
/// Tracks document-state ownership for one logical workspace. Views remain host-owned and are not tracked here.
/// </summary>
internal sealed class ScreenStateLifetimeTracker : IAsyncDisposable
{
    private const string DisposalDiagnosticCode = "StateDisposalFailed";

    private readonly WorkspaceManager _workspace;
    private readonly object _sync = new();
    private ScreenCatalog _catalog;
    private readonly Dictionary<WorkspaceTab, TrackedState> _trackedTabs =
        new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<object, SharedState> _sharedStates =
        new(ReferenceEqualityComparer.Instance);
    private readonly ConditionalWeakTable<object, OwnershipMarker> _consumerOwnedStates = new();
    private readonly ConditionalWeakTable<object, OwnershipMarker> _disposedStates = new();
    private readonly ConcurrentDictionary<Task, byte> _pendingDisposals = new();
    private bool _disposed;

    internal ScreenStateLifetimeTracker(WorkspaceManager workspace, ScreenCatalog catalog)
    {
        _workspace = workspace ?? throw new ArgumentNullException(nameof(workspace));
        _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));

        _workspace.TabClosed += OnTabClosed;
        _workspace.RecentlyClosedTabsChanged += OnRecentlyClosedTabsChanged;
        _workspace.WindowRemoved += OnWindowRemoved;
    }

    internal void UpdateCatalog(ScreenCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        lock (_sync)
            _catalog = catalog;
    }

    internal bool IsStateKnown(object state)
    {
        lock (_sync)
        {
            return _sharedStates.ContainsKey(state) ||
                _consumerOwnedStates.TryGetValue(state, out _) ||
                _disposedStates.TryGetValue(state, out _);
        }
    }

    /// <summary>
    /// Atomically claims disposal for a library-owned state that has not been tracked by this workspace.
    /// Returns false when the state is already tracked, consumer-owned, or disposed.
    /// </summary>
    internal bool TryMarkUntrackedStateForDisposal(object state)
    {
        ArgumentNullException.ThrowIfNull(state);
        lock (_sync)
        {
            if (_sharedStates.ContainsKey(state) ||
                _consumerOwnedStates.TryGetValue(state, out _) ||
                _disposedStates.TryGetValue(state, out _))
                return false;

            _disposedStates.Add(state, new OwnershipMarker());
            return true;
        }
    }

    /// <summary>
    /// Associates a tab's current state with the ownership resolved from the state source.
    /// Call immediately after a newly-created or restored tab has been committed with its state.
    /// </summary>
    internal void Track(
        WorkspaceTab tab,
        ScreenRegistration registration,
        ScreenStateSource source)
    {
        DisposalWork? disposal = null;
        lock (_sync)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            ArgumentNullException.ThrowIfNull(tab);
            ArgumentNullException.ThrowIfNull(registration);

            var state = tab.State;
            if (state is null || (state is not IDisposable && state is not IAsyncDisposable))
                return;

            if (_disposedStates.TryGetValue(state, out _))
                throw new InvalidOperationException("A document state instance that has already been disposed cannot be tracked again.");

            var ownership = registration.ResolveStateOwnership(source);
            if (ownership == ScreenStateOwnership.Consumer)
                _consumerOwnedStates.GetValue(state, static _ => new OwnershipMarker());

            if (_trackedTabs.TryGetValue(tab, out var existing))
            {
                if (ReferenceEquals(existing.State, state))
                {
                    _trackedTabs[tab] = new TrackedState(state, registration);
                    return;
                }

                _trackedTabs.Remove(tab);
                disposal = ReleaseStateReferenceUnderLock(tab, existing);
            }

            if (!_sharedStates.TryGetValue(state, out var shared))
            {
                shared = new SharedState();
                _sharedStates.Add(state, shared);
            }

            shared.ReferenceCount++;
            _trackedTabs.Add(tab, new TrackedState(state, registration));
        }

        if (disposal is not null)
            ScheduleDisposal(disposal);
    }

    /// <summary>Waits for asynchronous state disposals already scheduled by lifecycle notifications.</summary>
    internal async Task WaitForPendingDisposalsAsync()
    {
        while (true)
        {
            var pending = _pendingDisposals.Keys.ToArray();
            if (pending.Length == 0)
                return;

            await Task.WhenAll(pending).ConfigureAwait(false);
        }
    }

    public async ValueTask DisposeAsync()
    {
        lock (_sync)
        {
            if (_disposed)
                return;
            _disposed = true;
        }

        _workspace.TabClosed -= OnTabClosed;
        _workspace.RecentlyClosedTabsChanged -= OnRecentlyClosedTabsChanged;
        _workspace.WindowRemoved -= OnWindowRemoved;

        // Disposing the tracker does not end live tab lifetimes. The owning workspace must close/remove
        // its windows first; this method only drains disposals that were already committed.
        await WaitForPendingDisposalsAsync().ConfigureAwait(false);
    }

    private void OnTabClosed(object? sender, WorkspaceTabEventArgs args) =>
        Reconcile(args.Tab);

    private void OnRecentlyClosedTabsChanged(
        object? sender,
        WorkspaceRecentlyClosedTabsChangedEventArgs args)
    {
        foreach (var tab in args.AffectedTabs)
            Reconcile(tab);
    }

    private void OnWindowRemoved(object? sender, WorkspaceWindow window) =>
        ReconcileAll();

    private void ReconcileAll()
    {
        WorkspaceTab[] tabs;
        lock (_sync)
            tabs = _trackedTabs.Keys.ToArray();

        foreach (var tab in tabs)
            Reconcile(tab);
    }

    private void Reconcile(WorkspaceTab tab)
    {
        DisposalWork? disposal;
        lock (_sync)
        {
            if (IsRetainedByWorkspace(tab) || !_trackedTabs.Remove(tab, out var tracked))
                return;

            disposal = ReleaseStateReferenceUnderLock(tab, tracked);
        }

        if (disposal is not null)
            ScheduleDisposal(disposal);
    }

    private bool IsRetainedByWorkspace(WorkspaceTab tab) =>
        _workspace.Windows.Any(window =>
            window.TabManager.Tabs.Any(candidate => ReferenceEquals(candidate, tab)) ||
            window.TabManager.RecentlyClosedTabs.Any(candidate => ReferenceEquals(candidate, tab)));

    private DisposalWork? ReleaseStateReferenceUnderLock(WorkspaceTab tab, TrackedState tracked)
    {
        if (!_sharedStates.TryGetValue(tracked.State, out var shared))
            return null;

        shared.ReferenceCount--;
        if (shared.ReferenceCount > 0)
            return null;

        _sharedStates.Remove(tracked.State);
        if (_consumerOwnedStates.TryGetValue(tracked.State, out _) ||
            _disposedStates.TryGetValue(tracked.State, out _))
            return null;

        // Claim disposal before invoking user code so untracked late results cannot race this release.
        _disposedStates.Add(tracked.State, new OwnershipMarker());
        return new DisposalWork(tab, tracked.Registration, tracked.State);
    }

    private void ScheduleDisposal(DisposalWork work)
    {
        var disposal = DisposeStateSafelyAsync(work.Tab, work.Registration, work.State);
        if (!disposal.IsCompleted)
        {
            _pendingDisposals.TryAdd(disposal, 0);
            _ = disposal.ContinueWith(
                completed => _pendingDisposals.TryRemove(completed, out _),
                CancellationToken.None,
                TaskContinuationOptions.ExecuteSynchronously,
                TaskScheduler.Default);
        }
    }

    private async Task DisposeStateSafelyAsync(
        WorkspaceTab tab,
        ScreenRegistration registration,
        object state)
    {
        try
        {
            if (state is IAsyncDisposable asyncDisposable)
                await asyncDisposable.DisposeAsync().ConfigureAwait(false);
            else if (state is IDisposable disposable)
                disposable.Dispose();
        }
        catch (Exception exception)
        {
            _catalog.ReportDiagnostic(new ScreenCatalogDiagnostic(
                DisposalDiagnosticCode,
                registration.Key.Value,
                tab.TabKey,
                $"Disposal of library-owned state for screen '{registration.Key.Value}' failed.",
                exception));
        }
    }

    private sealed record TrackedState(object State, ScreenRegistration Registration);
    private sealed record DisposalWork(WorkspaceTab Tab, ScreenRegistration Registration, object State);

    private sealed class SharedState
    {
        internal int ReferenceCount { get; set; }
    }

    private sealed class OwnershipMarker { }
}
