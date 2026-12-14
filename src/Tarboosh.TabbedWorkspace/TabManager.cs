using Tarboosh.TabbedWorkspace.Events;
using Tarboosh.TabbedWorkspace.Models;

namespace Tarboosh.TabbedWorkspace;

/// <summary>Owns tab membership, ordering, and activation for one logical window.</summary>
public sealed class TabManager
{
    private readonly List<WorkspaceTab> _tabs = [];
    private readonly List<ClosedTabEntry> _recentlyClosed = [];
    private readonly List<string> _activationHistory = [];
    private int _recentlyClosedLimit = 10;

    public IReadOnlyList<WorkspaceTab> Tabs => _tabs;
    public IReadOnlyList<WorkspaceTab> RecentlyClosedTabs =>
        _recentlyClosed.Select(entry => entry.Tab).ToArray();

    /// <summary>Maximum number of recently closed tabs retained for reopening. Set to zero to disable history.</summary>
    public int RecentlyClosedLimit
    {
        get => _recentlyClosedLimit;
        set
        {
            if (value < 0)
                throw new ArgumentOutOfRangeException(nameof(value));

            if (_recentlyClosedLimit == value)
                return;

            _recentlyClosedLimit = value;
            if (value == 0)
            {
                var cleared = _recentlyClosed.Select(entry => entry.Tab).ToArray();
                _recentlyClosed.Clear();
                PublishRecentlyClosedTabsChanged(cleared, RecentlyClosedTabsChangeReason.Cleared);
            }
            else if (_recentlyClosed.Count > value)
            {
                var evicted = _recentlyClosed.Skip(value).Select(entry => entry.Tab).ToArray();
                _recentlyClosed.RemoveRange(value, _recentlyClosed.Count - value);
                PublishRecentlyClosedTabsChanged(evicted, RecentlyClosedTabsChangeReason.EvictedByLimit);
            }
        }
    }

    public WorkspaceTab? ActiveTab { get; private set; }

    /// <summary>Controls the next active tab when the active tab is removed. Defaults to the existing next-then-previous behavior.</summary>
    public ActiveTabRemovalBehavior ActiveTabRemovalBehavior { get; set; } = global::Tarboosh.TabbedWorkspace.ActiveTabRemovalBehavior.Next;

    public event EventHandler<WorkspaceTab>? TabAdded;
    public event EventHandler<WorkspaceTab>? TabRemoved;
    public event EventHandler<WorkspaceTab?>? ActiveTabChanged;
    public event EventHandler? TabOrderChanged;
    public event EventHandler<RecentlyClosedTabsChangedEventArgs>? RecentlyClosedTabsChanged;

    public void Add(WorkspaceTab tab, int? index = null, bool activate = true)
    {
        ArgumentNullException.ThrowIfNull(tab);
        EnsureTabDoesNotExist(tab.Id);

        var pinnedCount = _tabs.Count(x => x.IsPinned);
        var insertionIndex = index ?? (tab.IsPinned ? pinnedCount : _tabs.Count);
        ValidateInsertionIndex(insertionIndex);
        ValidatePinnedInsertion(tab, insertionIndex, pinnedCount);
        var previousActive = ActiveTab;

        var invalidatedHistory = InvalidateRecentlyClosedTabId(tab.Id);
        _tabs.Insert(insertionIndex, tab);
        if (activate || ActiveTab is null)
        {
            ActiveTab = tab;
            RecordActivation(tab);
        }

        try
        {
            TabAdded?.Invoke(this, tab);
            if (!ReferenceEquals(previousActive, ActiveTab))
                ActiveTabChanged?.Invoke(this, ActiveTab);
            if (insertionIndex != _tabs.Count - 1)
                TabOrderChanged?.Invoke(this, EventArgs.Empty);
        }
        finally
        {
            PublishRecentlyClosedTabsChanged(
                invalidatedHistory, RecentlyClosedTabsChangeReason.InvalidatedByTabIdReuse);
        }
    }

    public bool Activate(string tabId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tabId);
        var tab = Find(tabId);
        if (tab is null)
            return false;
        if (ReferenceEquals(ActiveTab, tab))
            return true;

        ActiveTab = tab;
        RecordActivation(tab);
        ActiveTabChanged?.Invoke(this, ActiveTab);
        return true;
    }

    /// <summary>Clears the active tab without removing it from this manager.</summary>
    /// <returns><see langword="true"/> when an active tab was cleared; otherwise, <see langword="false"/>.</returns>
    public bool ClearActiveTab()
    {
        if (ActiveTab is null)
            return false;

        ActiveTab = null;
        ActiveTabChanged?.Invoke(this, null);
        return true;
    }

    /// <summary>
    /// Closes a tab, optionally asking the host to confirm discarding unsaved changes.
    /// </summary>
    public async ValueTask<bool> CloseAsync(
        string tabId,
        Func<WorkspaceTab, CancellationToken, ValueTask<bool>>? confirmUnsavedChanges = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tabId);
        cancellationToken.ThrowIfCancellationRequested();

        var tab = Find(tabId);
        if (tab is null || !tab.CanClose)
            return false;

        if (tab.HasUnsavedChanges)
        {
            if (confirmUnsavedChanges is null ||
                !await confirmUnsavedChanges(tab, cancellationToken))
                return false;
        }

        cancellationToken.ThrowIfCancellationRequested();
        var currentTab = Find(tabId);
        if (!ReferenceEquals(tab, currentTab) || !tab.CanClose)
            return false;

        if (tab.HasUnsavedChanges)
            tab.HasUnsavedChanges = false;

        return RemoveCore(tabId);
    }

    /// <summary>
    /// Closes every tab that allows individual closing as one two-phase operation. Tabs with
    /// <see cref="WorkspaceTab.CanClose"/> set to <see langword="false"/> remain open.
    /// All required unsaved-change guards must pass and the original tab snapshot must remain
    /// unchanged before any tab is removed.
    /// </summary>
    public async ValueTask<bool> CloseAllAsync(
        Func<WorkspaceTab, CancellationToken, ValueTask<bool>>? confirmUnsavedChanges = null,
        CancellationToken cancellationToken = default)
    {
        var preparation = await PrepareCloseAllAsync(confirmUnsavedChanges, cancellationToken);
        if (preparation is null || !CanCommitCloseAll(preparation))
            return false;

        var commit = CommitCloseAll(preparation);
        PublishCloseAll(commit);
        return true;
    }

    internal sealed class ClosePreparation(
        TabManager owner,
        WorkspaceTab[] originalTabs,
        WorkspaceTab[] tabs,
        WorkspaceTab? previousActive,
        HashSet<string> confirmedDirtyIds,
        bool requireCanClose)
    {
        internal TabManager Owner { get; } = owner;
        internal WorkspaceTab[] OriginalTabs { get; } = originalTabs;
        internal WorkspaceTab[] Tabs { get; } = tabs;
        internal WorkspaceTab? PreviousActive { get; } = previousActive;
        internal HashSet<string> ConfirmedDirtyIds { get; } = confirmedDirtyIds;
        internal bool RequireCanClose { get; } = requireCanClose;
    }

    internal sealed record CloseCommit(
        WorkspaceTab[] RemovedTabs,
        WorkspaceTab? PreviousActive,
        WorkspaceTab? CurrentActive,
        WorkspaceTab[] EvictedRecentlyClosedTabs);

    internal ValueTask<ClosePreparation?> PrepareCloseAllAsync(
        Func<WorkspaceTab, CancellationToken, ValueTask<bool>>? confirmUnsavedChanges,
        CancellationToken cancellationToken) =>
        PrepareCloseAsync(confirmUnsavedChanges, includeNonClosableTabs: false, cancellationToken: cancellationToken);

    internal ValueTask<ClosePreparation?> PrepareCloseForShutdownAsync(
        Func<WorkspaceTab, CancellationToken, ValueTask<bool>>? confirmUnsavedChanges,
        CancellationToken cancellationToken) =>
        PrepareCloseAsync(confirmUnsavedChanges, includeNonClosableTabs: true, cancellationToken: cancellationToken);

    private async ValueTask<ClosePreparation?> PrepareCloseAsync(
        Func<WorkspaceTab, CancellationToken, ValueTask<bool>>? confirmUnsavedChanges,
        bool includeNonClosableTabs,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var originalSnapshot = _tabs.ToArray();
        var snapshot = includeNonClosableTabs
            ? originalSnapshot
            : originalSnapshot.Where(tab => tab.CanClose).ToArray();
        var confirmedDirtyIds = new HashSet<string>(StringComparer.Ordinal);

        foreach (var tab in snapshot)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!tab.HasUnsavedChanges)
                continue;

            if (confirmUnsavedChanges is null ||
                !await confirmUnsavedChanges(tab, cancellationToken))
                return null;

            confirmedDirtyIds.Add(tab.Id);
        }

        cancellationToken.ThrowIfCancellationRequested();
        return new ClosePreparation(
            this,
            originalSnapshot,
            snapshot,
            ActiveTab,
            confirmedDirtyIds,
            requireCanClose: !includeNonClosableTabs);
    }

    internal bool CanCommitCloseAll(ClosePreparation preparation)
    {
        if (!ReferenceEquals(preparation.Owner, this) ||
            _tabs.Count != preparation.OriginalTabs.Length)
            return false;

        for (var index = 0; index < preparation.OriginalTabs.Length; index++)
        {
            if (!ReferenceEquals(_tabs[index], preparation.OriginalTabs[index]))
                return false;
        }

        foreach (var tab in preparation.Tabs)
        {
            if ((preparation.RequireCanClose && !tab.CanClose) ||
                (tab.HasUnsavedChanges && !preparation.ConfirmedDirtyIds.Contains(tab.Id)))
                return false;
        }

        return true;
    }

    internal CloseCommit CommitCloseAll(ClosePreparation preparation)
    {
        if (!CanCommitCloseAll(preparation))
            throw new InvalidOperationException("The tab collection changed after close preparation.");

        var removed = preparation.Tabs;
        var previousActive = ActiveTab;
        var evictedRecentlyClosedTabs = new List<WorkspaceTab>();
        for (var index = removed.Length - 1; index >= 0; index--)
        {
            var tab = removed[index];
            var originalIndex = Array.IndexOf(preparation.OriginalTabs, tab);
            if (tab.HasUnsavedChanges)
                tab.HasUnsavedChanges = false;
            evictedRecentlyClosedTabs.AddRange(RecordRecentlyClosed(tab, originalIndex));
            _activationHistory.RemoveAll(id => string.Equals(id, tab.Id, StringComparison.Ordinal));
        }

        if (removed.Length > 0)
        {
            var removedSet = new HashSet<WorkspaceTab>(removed);
            var activeRemovedIndex = previousActive is null
                ? -1
                : Array.IndexOf(preparation.OriginalTabs, previousActive);
            var removedBeforeActive = activeRemovedIndex < 0
                ? 0
                : preparation.OriginalTabs
                    .Take(activeRemovedIndex)
                    .Count(removedSet.Contains);
            _tabs.RemoveAll(removedSet.Contains);

            if (previousActive is not null && removedSet.Contains(previousActive))
            {
                var survivingActiveIndex = activeRemovedIndex - removedBeforeActive;
                ActiveTab = GetReplacementActiveTab(Math.Min(survivingActiveIndex, _tabs.Count - 1));
                RecordActivation(ActiveTab);
            }
        }

        return new CloseCommit(removed, previousActive, ActiveTab, evictedRecentlyClosedTabs.ToArray());
    }

    internal void PublishCloseAll(CloseCommit commit)
    {
        List<Exception>? failures = null;
        foreach (var tab in commit.RemovedTabs)
        {
            try { TabRemoved?.Invoke(this, tab); }
            catch (Exception exception) { (failures ??= []).Add(exception); }
        }

        if (!ReferenceEquals(commit.PreviousActive, commit.CurrentActive))
        {
            try { ActiveTabChanged?.Invoke(this, commit.CurrentActive); }
            catch (Exception exception) { (failures ??= []).Add(exception); }
        }

        if (commit.RemovedTabs.Length > 0)
        {
            try { TabOrderChanged?.Invoke(this, EventArgs.Empty); }
            catch (Exception exception) { (failures ??= []).Add(exception); }
        }

        try
        {
            PublishRecentlyClosedTabsChanged(
                commit.EvictedRecentlyClosedTabs, RecentlyClosedTabsChangeReason.EvictedByLimit);
        }
        catch (Exception exception)
        {
            (failures ??= []).Add(exception);
        }

        if (failures is not null)
            throw new AggregateException("One or more observers failed while the tabs were being closed.", failures);
    }

    /// <summary>
    /// Removes a clean, closable tab immediately. Use CloseAsync for tabs with unsaved changes.
    /// </summary>
    public bool Remove(string tabId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tabId);
        var tab = Find(tabId);
        if (tab is null || !tab.CanClose || tab.HasUnsavedChanges)
            return false;

        return RemoveCore(tabId);
    }

    private bool RemoveCore(string tabId)
    {
        var index = IndexOf(tabId);
        if (index < 0)
            return false;

        var removed = _tabs[index];
        if (!removed.CanClose)
            return false;

        var previousActive = ActiveTab;
        _tabs.RemoveAt(index);
        var evictedRecentlyClosedTabs = RecordRecentlyClosed(removed, index);
        _activationHistory.RemoveAll(id => string.Equals(id, removed.Id, StringComparison.Ordinal));
        if (ReferenceEquals(ActiveTab, removed))
        {
            ActiveTab = GetReplacementActiveTab(index);
            RecordActivation(ActiveTab);
        }

        try
        {
            TabRemoved?.Invoke(this, removed);
            if (!ReferenceEquals(previousActive, ActiveTab))
                ActiveTabChanged?.Invoke(this, ActiveTab);
            if (index < _tabs.Count)
                TabOrderChanged?.Invoke(this, EventArgs.Empty);
        }
        finally
        {
            PublishRecentlyClosedTabsChanged(
                evictedRecentlyClosedTabs, RecentlyClosedTabsChangeReason.EvictedByLimit);
        }

        return true;
    }


    /// <summary>Reopens the most recently closed tab, restoring its logical state and approximate position.</summary>
    public WorkspaceTab? ReopenLastClosed()
    {
        if (_recentlyClosed.Count == 0)
            return null;

        var entry = _recentlyClosed[0];
        if (_tabs.Any(tab => string.Equals(tab.Id, entry.Tab.Id, StringComparison.Ordinal)))
            return null;

        var pinnedCount = _tabs.Count(tab => tab.IsPinned);
        var desiredIndex = Math.Clamp(entry.Index, 0, _tabs.Count);
        var insertionIndex = entry.Tab.IsPinned
            ? Math.Min(desiredIndex, pinnedCount)
            : Math.Max(desiredIndex, pinnedCount);

        _recentlyClosed.RemoveAt(0);
        try
        {
            Add(entry.Tab, insertionIndex, activate: true);
        }
        finally
        {
            PublishRecentlyClosedTabsChanged([entry.Tab], RecentlyClosedTabsChangeReason.Reopened);
        }

        return entry.Tab;
    }

    /// <summary>Clears retained recently closed tabs and reports every tab released from history.</summary>
    /// <returns><see langword="true"/> when one or more history entries were cleared.</returns>
    public bool ClearRecentlyClosed()
    {
        if (_recentlyClosed.Count == 0)
            return false;

        var cleared = _recentlyClosed.Select(entry => entry.Tab).ToArray();
        _recentlyClosed.Clear();
        PublishRecentlyClosedTabsChanged(cleared, RecentlyClosedTabsChangeReason.Cleared);
        return true;
    }

    private WorkspaceTab[] InvalidateRecentlyClosedTabId(string tabId)
    {
        var invalidated = _recentlyClosed
            .Where(entry => string.Equals(entry.Tab.Id, tabId, StringComparison.Ordinal))
            .Select(entry => entry.Tab)
            .ToArray();
        _recentlyClosed.RemoveAll(entry => string.Equals(entry.Tab.Id, tabId, StringComparison.Ordinal));
        return invalidated;
    }

    private WorkspaceTab[] RecordRecentlyClosed(WorkspaceTab tab, int index)
    {
        if (RecentlyClosedLimit == 0)
            return [];

        _recentlyClosed.RemoveAll(entry => string.Equals(entry.Tab.Id, tab.Id, StringComparison.Ordinal));
        _recentlyClosed.Insert(0, new ClosedTabEntry(tab, index));
        if (_recentlyClosed.Count <= RecentlyClosedLimit)
            return [];

        var evicted = _recentlyClosed
            .Skip(RecentlyClosedLimit)
            .Select(entry => entry.Tab)
            .ToArray();
        _recentlyClosed.RemoveRange(RecentlyClosedLimit, _recentlyClosed.Count - RecentlyClosedLimit);
        return evicted;
    }

    private void PublishRecentlyClosedTabsChanged(
        IReadOnlyList<WorkspaceTab> affectedTabs,
        RecentlyClosedTabsChangeReason reason)
    {
        if (affectedTabs.Count == 0)
            return;

        RecentlyClosedTabsChanged?.Invoke(this, new RecentlyClosedTabsChangedEventArgs(affectedTabs, reason));
    }

    private sealed record ClosedTabEntry(WorkspaceTab Tab, int Index);

    public bool Move(string tabId, int newIndex)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tabId);
        var oldIndex = IndexOf(tabId);
        if (oldIndex < 0)
            return false;
        if (newIndex < 0 || newIndex >= _tabs.Count)
            throw new ArgumentOutOfRangeException(nameof(newIndex));
        if (oldIndex == newIndex)
            return true;

        var tab = _tabs[oldIndex];
        var pinnedCount = _tabs.Count(x => x.IsPinned);
        if ((tab.IsPinned && newIndex >= pinnedCount) || (!tab.IsPinned && newIndex < pinnedCount))
            throw new InvalidOperationException("Tabs cannot be moved across the pinned and unpinned boundary.");

        _tabs.RemoveAt(oldIndex);
        _tabs.Insert(newIndex, tab);
        TabOrderChanged?.Invoke(this, EventArgs.Empty);
        return true;
    }

    public bool SetPinned(string tabId, bool isPinned)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tabId);
        var tab = Find(tabId);
        if (tab is null)
            return false;
        if (tab.IsPinned == isPinned)
            return true;

        _tabs.Remove(tab);
        tab.SetPinned(isPinned);
        var insertionIndex = _tabs.TakeWhile(x => x.IsPinned).Count();
        _tabs.Insert(insertionIndex, tab);
        TabOrderChanged?.Invoke(this, EventArgs.Empty);
        return true;
    }

    internal WorkspaceTab? DetachForTransfer(
        string tabId,
        out WorkspaceTab? previousActive,
        out WorkspaceTab? currentActive)
    {
        var index = IndexOf(tabId);
        previousActive = ActiveTab;
        if (index < 0)
        {
            currentActive = ActiveTab;
            return null;
        }

        var tab = _tabs[index];
        _tabs.RemoveAt(index);
        _activationHistory.RemoveAll(id => string.Equals(id, tab.Id, StringComparison.Ordinal));
        if (ReferenceEquals(ActiveTab, tab))
        {
            ActiveTab = GetReplacementActiveTab(index);
            RecordActivation(ActiveTab);
        }

        currentActive = ActiveTab;
        return tab;
    }

    internal int GetInsertionIndexFor(WorkspaceTab tab) =>
        tab.IsPinned ? _tabs.Count(x => x.IsPinned) : _tabs.Count;

    internal void ValidateTransferInsertion(WorkspaceTab tab, int index)
    {
        ValidateInsertionIndex(index);
        ValidatePinnedInsertion(tab, index, _tabs.Count(x => x.IsPinned));
    }

    internal void AttachTransferred(
        WorkspaceTab tab,
        int index,
        bool activate,
        out WorkspaceTab? previousActive,
        out WorkspaceTab? currentActive,
        out WorkspaceTab[] invalidatedHistory)
    {
        ArgumentNullException.ThrowIfNull(tab);
        EnsureTabDoesNotExist(tab.Id);
        ValidateInsertionIndex(index);
        ValidatePinnedInsertion(tab, index, _tabs.Count(x => x.IsPinned));

        previousActive = ActiveTab;
        invalidatedHistory = InvalidateRecentlyClosedTabId(tab.Id);
        _tabs.Insert(index, tab);
        if (activate || ActiveTab is null)
        {
            ActiveTab = tab;
            RecordActivation(tab);
        }
        currentActive = ActiveTab;
    }

    internal void PublishTransferOut(
        WorkspaceTab tab,
        WorkspaceTab? previousActive,
        WorkspaceTab? currentActive)
    {
        TabRemoved?.Invoke(this, tab);
        if (!ReferenceEquals(previousActive, currentActive))
            ActiveTabChanged?.Invoke(this, currentActive);
        TabOrderChanged?.Invoke(this, EventArgs.Empty);
    }

    internal void PublishTransferIn(
        WorkspaceTab tab,
        WorkspaceTab? previousActive,
        WorkspaceTab? currentActive,
        IReadOnlyList<WorkspaceTab> invalidatedHistory)
    {
        try
        {
            TabAdded?.Invoke(this, tab);
            if (!ReferenceEquals(previousActive, currentActive))
                ActiveTabChanged?.Invoke(this, currentActive);
            TabOrderChanged?.Invoke(this, EventArgs.Empty);
        }
        finally
        {
            PublishRecentlyClosedTabsChanged(
                invalidatedHistory, RecentlyClosedTabsChangeReason.InvalidatedByTabIdReuse);
        }
    }

    internal void SetActiveTabForRestore(string? tabId)
    {
        WorkspaceTab? requested = null;
        if (tabId is not null)
        {
            requested = Find(tabId)
                ?? throw new ArgumentException($"Tab '{tabId}' does not exist in this manager.", nameof(tabId));
        }

        if (ReferenceEquals(ActiveTab, requested))
            return;

        ActiveTab = requested;
        _activationHistory.Clear();
        RecordActivation(requested);
        ActiveTabChanged?.Invoke(this, ActiveTab);
    }

    private void RecordActivation(WorkspaceTab? tab)
    {
        if (tab is null)
            return;

        _activationHistory.RemoveAll(id => string.Equals(id, tab.Id, StringComparison.Ordinal));
        _activationHistory.Insert(0, tab.Id);
    }

    private WorkspaceTab? GetReplacementActiveTab(int removedIndex)
    {
        if (_tabs.Count == 0 || ActiveTabRemovalBehavior == global::Tarboosh.TabbedWorkspace.ActiveTabRemovalBehavior.None)
            return null;

        return ActiveTabRemovalBehavior switch
        {
            global::Tarboosh.TabbedWorkspace.ActiveTabRemovalBehavior.First => _tabs[0],
            global::Tarboosh.TabbedWorkspace.ActiveTabRemovalBehavior.Previous =>
                removedIndex > 0 ? _tabs[removedIndex - 1] : _tabs[0],
            global::Tarboosh.TabbedWorkspace.ActiveTabRemovalBehavior.MostRecentlyUsed =>
                _activationHistory.Select(Find).FirstOrDefault(tab => tab is not null) ?? _tabs[0],
            _ => removedIndex < _tabs.Count ? _tabs[removedIndex] : _tabs[^1]
        };
    }

    private WorkspaceTab? Find(string tabId) =>
        _tabs.FirstOrDefault(tab => string.Equals(tab.Id, tabId, StringComparison.Ordinal));

    private int IndexOf(string tabId) =>
        _tabs.FindIndex(tab => string.Equals(tab.Id, tabId, StringComparison.Ordinal));

    private void EnsureTabDoesNotExist(string tabId)
    {
        if (_tabs.Any(tab => string.Equals(tab.Id, tabId, StringComparison.Ordinal)))
            throw new InvalidOperationException($"A tab with id '{tabId}' already exists.");
    }

    private void ValidateInsertionIndex(int index)
    {
        if (index < 0 || index > _tabs.Count)
            throw new ArgumentOutOfRangeException(nameof(index));
    }

    private static void ValidatePinnedInsertion(WorkspaceTab tab, int index, int pinnedCount)
    {
        if ((tab.IsPinned && index > pinnedCount) || (!tab.IsPinned && index < pinnedCount))
            throw new InvalidOperationException("Pinned tabs must remain before unpinned tabs.");
    }
}
