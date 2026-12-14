using Tarboosh.TabbedWorkspace.Events;
using Tarboosh.TabbedWorkspace.Models;

namespace Tarboosh.TabbedWorkspace;

/// <summary>
/// Coordinates logical workspace windows. It deliberately has no dependency on WPF.
/// </summary>
public sealed class WorkspaceManager
{
    private readonly List<WorkspaceWindow> _windows = [];
    private readonly Dictionary<WorkspaceWindow, WindowSubscriptions> _windowSubscriptions = new();

    public IReadOnlyList<WorkspaceWindow> Windows => _windows;
    public WorkspaceWindow? ActiveWindow { get; private set; }

    /// <summary>Default policy used by workspace-level tab opens. Direct TabManager operations remain local operations.</summary>
    public DuplicateTabPolicy DuplicatePolicy { get; set; } = DuplicateTabPolicy.AllowMultiple;

    public event EventHandler<WorkspaceWindow>? WindowAdded;
    public event EventHandler<WorkspaceWindow>? WindowRemoved;
    public event EventHandler<WorkspaceWindow?>? ActiveWindowChanged;
    public event EventHandler<TabTransferredEventArgs>? TabTransferred;
    public event EventHandler<WorkspaceTabEventArgs>? TabOpened;
    public event EventHandler<WorkspaceTabEventArgs>? TabClosed;
    public event EventHandler<WorkspaceTabActivationChangedEventArgs>? TabActivated;
    public event EventHandler<WorkspaceTabOrderChangedEventArgs>? TabOrderChanged;
    public event EventHandler<WorkspaceRecentlyClosedTabsChangedEventArgs>? RecentlyClosedTabsChanged;

    /// <summary>Creates and registers a logical window. IDs are unique within this workspace.</summary>
    public WorkspaceWindow CreateWindow(string? id = null, bool activate = true)
    {
        var windowId = string.IsNullOrWhiteSpace(id) ? Guid.NewGuid().ToString("N") : id;
        if (_windows.Any(window => string.Equals(window.Id, windowId, StringComparison.Ordinal)))
            throw new InvalidOperationException($"A workspace window with id '{windowId}' already exists.");

        var window = new WorkspaceWindow(windowId);
        _windows.Add(window);
        SubscribeWindow(window);
        WindowAdded?.Invoke(this, window);

        if (activate || ActiveWindow is null)
            SetActiveWindow(window);

        return window;
    }

    /// <summary>
    /// Opens a logical tab in a registered window while applying the workspace-wide duplicate-key policy.
    /// Use this method when single-instance behavior is required; direct TabManager.Add calls are intentionally local.
    /// </summary>
    public WorkspaceTabOpenResult OpenTab(
        string windowId,
        WorkspaceTab tab,
        int? index = null,
        bool activate = true)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(windowId);
        ArgumentNullException.ThrowIfNull(tab);

        var target = FindWindow(windowId)
            ?? throw new ArgumentException($"Workspace window '{windowId}' is not registered.", nameof(windowId));

        if (_windows.Any(window => window.TabManager.Tabs.Any(existing =>
                ReferenceEquals(existing, tab))))
            throw new InvalidOperationException("The same tab instance cannot belong to multiple workspace windows.");

        if (_windows.Any(window => window.TabManager.Tabs.Any(existing =>
                string.Equals(existing.Id, tab.Id, StringComparison.Ordinal))))
            throw new InvalidOperationException($"A tab instance with id '{tab.Id}' already exists in this workspace.");

        var duplicate = FindByTabKey(tab.TabKey);
        if (duplicate is not null && DuplicatePolicy != DuplicateTabPolicy.AllowMultiple)
        {
            if (DuplicatePolicy == DuplicateTabPolicy.ActivateExisting)
            {
                duplicate.Value.Window.TabManager.Activate(duplicate.Value.Tab.Id);
                SetActiveWindow(duplicate.Value.Window);
                return new WorkspaceTabOpenResult(
                    WorkspaceTabOpenStatus.ActivatedExisting,
                    duplicate.Value.Window,
                    duplicate.Value.Tab);
            }

            return new WorkspaceTabOpenResult(WorkspaceTabOpenStatus.Rejected, target, tab);
        }

        target.TabManager.Add(tab, index, activate);
        return new WorkspaceTabOpenResult(WorkspaceTabOpenStatus.Added, target, tab);
    }

    /// <summary>
    /// Atomically applies the duplicate policy for a logical tab key and creates a tab only when the request will be added.
    /// The factory must be synchronous, fast, and must not re-enter this workspace manager.
    /// </summary>
    /// <remarks>
    /// For <see cref="WorkspaceTabOpenStatus.ActivatedExisting"/> and
    /// <see cref="WorkspaceTabOpenStatus.Rejected"/>, the factory is never invoked and the result
    /// identifies the existing tab that matched the requested key.
    /// </remarks>
    public WorkspaceTabOpenResult OpenTab(
        string windowId,
        string tabKey,
        Func<WorkspaceTab> tabFactory,
        DuplicateTabPolicy? policyOverride = null,
        int? index = null,
        bool activate = true)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(windowId);
        ArgumentException.ThrowIfNullOrWhiteSpace(tabKey);
        ArgumentNullException.ThrowIfNull(tabFactory);

        var target = FindWindow(windowId)
            ?? throw new ArgumentException($"Workspace window '{windowId}' is not registered.", nameof(windowId));
        var policy = policyOverride ?? DuplicatePolicy;
        if (policy is not (DuplicateTabPolicy.AllowMultiple or
            DuplicateTabPolicy.ActivateExisting or DuplicateTabPolicy.RejectDuplicate))
            throw new ArgumentOutOfRangeException(nameof(policyOverride));

        var duplicate = FindByTabKey(tabKey);
        if (duplicate is not null && policy != DuplicateTabPolicy.AllowMultiple)
        {
            if (policy == DuplicateTabPolicy.ActivateExisting)
            {
                duplicate.Value.Window.TabManager.Activate(duplicate.Value.Tab.Id);
                SetActiveWindow(duplicate.Value.Window);
                return new WorkspaceTabOpenResult(
                    WorkspaceTabOpenStatus.ActivatedExisting,
                    duplicate.Value.Window,
                    duplicate.Value.Tab);
            }

            return new WorkspaceTabOpenResult(
                WorkspaceTabOpenStatus.Rejected,
                duplicate.Value.Window,
                duplicate.Value.Tab);
        }

        var tab = tabFactory()
            ?? throw new InvalidOperationException("The tab factory returned null.");
        if (!string.Equals(tab.TabKey, tabKey, StringComparison.Ordinal))
            throw new InvalidOperationException(
                $"The tab factory returned TabKey '{tab.TabKey}', but '{tabKey}' was requested.");

        if (_windows.Any(window => window.TabManager.Tabs.Any(existing =>
                ReferenceEquals(existing, tab))))
            throw new InvalidOperationException("The same tab instance cannot belong to multiple workspace windows.");

        if (_windows.Any(window => window.TabManager.Tabs.Any(existing =>
                string.Equals(existing.Id, tab.Id, StringComparison.Ordinal))))
            throw new InvalidOperationException($"A tab instance with id '{tab.Id}' already exists in this workspace.");

        target.TabManager.Add(tab, index, activate);
        return new WorkspaceTabOpenResult(WorkspaceTabOpenStatus.Added, target, tab);
    }

    /// <summary>Activates a registered window. Returns false when the ID is not registered.</summary>
    public bool ActivateWindow(string windowId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(windowId);
        var window = FindWindow(windowId);
        if (window is null)
            return false;

        SetActiveWindow(window);
        return true;
    }

    /// <summary>
    /// Removes an empty logical window. Non-empty windows must have their tabs moved or closed first.
    /// An empty workspace is allowed; no implicit replacement window is created.
    /// </summary>
    public bool RemoveWindow(string windowId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(windowId);
        var index = _windows.FindIndex(window =>
            string.Equals(window.Id, windowId, StringComparison.Ordinal));

        if (index < 0)
            return false;

        var window = _windows[index];
        if (window.TabManager.Tabs.Count > 0)
            return false;

        _windows.RemoveAt(index);
        UnsubscribeWindow(window);
        var wasActive = ReferenceEquals(ActiveWindow, window);
        if (wasActive)
        {
            ActiveWindow = _windows.Count == 0
                ? null
                : _windows[Math.Min(index, _windows.Count - 1)];
        }

        WindowRemoved?.Invoke(this, window);
        if (wasActive)
            ActiveWindowChanged?.Invoke(this, ActiveWindow);

        return true;
    }

    /// <summary>Shuts down one logical window, including non-closable tabs, after every dirty tab passes its unsaved-change guard.</summary>
    public async ValueTask<bool> CloseWindowAsync(
        string windowId,
        Func<WorkspaceTab, CancellationToken, ValueTask<bool>>? confirmUnsavedChanges = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(windowId);
        var window = FindWindow(windowId);
        if (window is null)
            return false;

        var preparation = await window.TabManager.PrepareCloseForShutdownAsync(
            confirmUnsavedChanges, cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();

        if (preparation is null ||
            !Windows.Contains(window) ||
            !window.TabManager.CanCommitCloseAll(preparation))
            return false;

        var commit = window.TabManager.CommitCloseAll(preparation);
        List<Exception>? failures = null;
        try { window.TabManager.PublishCloseAll(commit); }
        catch (Exception exception) { (failures ??= []).Add(exception); }

        try
        {
            if (!RemoveWindow(windowId))
                throw new InvalidOperationException("The workspace window could not be removed after its tabs were closed.");
        }
        catch (Exception exception)
        {
            (failures ??= []).Add(exception);
        }

        if (failures is not null)
            throw new AggregateException("The window was closed, but one or more lifecycle observers failed.", failures);

        return true;
    }

    /// <summary>
    /// Shuts down every logical window as one two-phase operation, including non-closable tabs.
    /// No window is mutated unless all dirty-tab guards pass and every original tab/window snapshot is still current.
    /// </summary>
    public async ValueTask<bool> CloseAllWindowsAsync(
        Func<WorkspaceTab, CancellationToken, ValueTask<bool>>? confirmUnsavedChanges = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var windowSnapshot = _windows.ToArray();
        var preparations = new List<(WorkspaceWindow Window, TabManager.ClosePreparation Preparation)>();

        foreach (var window in windowSnapshot)
        {
            var preparation = await window.TabManager.PrepareCloseForShutdownAsync(
                confirmUnsavedChanges, cancellationToken);
            if (preparation is null)
                return false;

            preparations.Add((window, preparation));
        }

        cancellationToken.ThrowIfCancellationRequested();
        if (_windows.Count != windowSnapshot.Length ||
            !_windows.SequenceEqual(windowSnapshot) ||
            preparations.Any(item => !item.Window.TabManager.CanCommitCloseAll(item.Preparation)))
            return false;

        var commits = preparations
            .Select(item => (item.Window, Commit: item.Window.TabManager.CommitCloseAll(item.Preparation)))
            .ToArray();

        var previousActive = ActiveWindow;
        List<Exception>? failures = null;
        foreach (var item in commits)
        {
            try { item.Window.TabManager.PublishCloseAll(item.Commit); }
            catch (Exception exception) { (failures ??= []).Add(exception); }
        }

        foreach (var item in commits)
            UnsubscribeWindow(item.Window);

        _windows.Clear();
        ActiveWindow = null;

        foreach (var item in commits)
        {
            try { WindowRemoved?.Invoke(this, item.Window); }
            catch (Exception exception) { (failures ??= []).Add(exception); }
        }

        if (previousActive is not null)
        {
            try { ActiveWindowChanged?.Invoke(this, null); }
            catch (Exception exception) { (failures ??= []).Add(exception); }
        }

        if (failures is not null)
            throw new AggregateException("The workspace was closed, but one or more lifecycle observers failed.", failures);

        return true;
    }

    /// <summary>
    /// Moves a logical tab between two registered windows. The operation commits both collections
    /// before publishing collection events, so event-handler failures cannot leave a tab lost.
    /// </summary>
    public bool TransferTab(
        string sourceWindowId,
        string destinationWindowId,
        string tabId,
        int? destinationIndex = null,
        bool activate = true)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceWindowId);
        ArgumentException.ThrowIfNullOrWhiteSpace(destinationWindowId);
        ArgumentException.ThrowIfNullOrWhiteSpace(tabId);

        var source = FindWindow(sourceWindowId);
        var destination = FindWindow(destinationWindowId);
        if (source is null || destination is null || ReferenceEquals(source, destination))
            return false;

        var sourceTabs = source.TabManager;
        var destinationTabs = destination.TabManager;
        var sourceIndex = IndexOf(sourceTabs, tabId);
        if (sourceIndex < 0)
            return false;

        var tab = sourceTabs.Tabs[sourceIndex];
        if (destinationTabs.Tabs.Any(existing =>
                string.Equals(existing.Id, tab.Id, StringComparison.Ordinal)))
            return false;

        var duplicateKey = destinationTabs.Tabs.FirstOrDefault(existing =>
            !ReferenceEquals(existing, tab) &&
            string.Equals(existing.TabKey, tab.TabKey, StringComparison.Ordinal));
        if (duplicateKey is not null && DuplicatePolicy != DuplicateTabPolicy.AllowMultiple)
        {
            if (DuplicatePolicy == DuplicateTabPolicy.ActivateExisting)
            {
                destinationTabs.Activate(duplicateKey.Id);
                SetActiveWindow(destination);
            }

            return false;
        }

        var insertionIndex = destinationIndex ?? destinationTabs.GetInsertionIndexFor(tab);
        destinationTabs.ValidateTransferInsertion(tab, insertionIndex);

        // Mutate both owners before notifying observers. All expected failure conditions
        // have been validated above; the same tab instance and its state are preserved.
        var removed = sourceTabs.DetachForTransfer(
            tabId, out var sourcePreviousActive, out var sourceCurrentActive);
        if (removed is null)
            return false;

        destinationTabs.AttachTransferred(
            removed, insertionIndex, activate,
            out var destinationPreviousActive, out var destinationCurrentActive,
            out var destinationInvalidatedHistory);

        sourceTabs.PublishTransferOut(removed, sourcePreviousActive, sourceCurrentActive);
        destinationTabs.PublishTransferIn(
            removed, destinationPreviousActive, destinationCurrentActive, destinationInvalidatedHistory);
        TabTransferred?.Invoke(this,
            new TabTransferredEventArgs(source, destination, removed, sourceIndex, insertionIndex));

        return true;
    }

    internal void SetActiveWindowForRestore(string? windowId)
    {
        WorkspaceWindow? requested = null;
        if (windowId is not null)
        {
            requested = FindWindow(windowId)
                ?? throw new ArgumentException($"Workspace window '{windowId}' does not exist.", nameof(windowId));
        }

        if (ReferenceEquals(ActiveWindow, requested))
            return;

        ActiveWindow = requested;
        ActiveWindowChanged?.Invoke(this, ActiveWindow);
    }

    private sealed record WindowSubscriptions(
        EventHandler<WorkspaceTab> TabAdded,
        EventHandler<WorkspaceTab> TabRemoved,
        EventHandler<WorkspaceTab?> ActiveTabChanged,
        EventHandler TabOrderChanged,
        EventHandler<RecentlyClosedTabsChangedEventArgs> RecentlyClosedTabsChanged);

    private void SubscribeWindow(WorkspaceWindow window)
    {
        EventHandler<WorkspaceTab> added = (_, tab) =>
            TabOpened?.Invoke(this, new WorkspaceTabEventArgs(window, tab));
        EventHandler<WorkspaceTab> removed = (_, tab) =>
            TabClosed?.Invoke(this, new WorkspaceTabEventArgs(window, tab));
        EventHandler<WorkspaceTab?> activated = (_, tab) =>
            TabActivated?.Invoke(this, new WorkspaceTabActivationChangedEventArgs(window, tab));
        EventHandler orderChanged = (_, _) =>
            TabOrderChanged?.Invoke(this, new WorkspaceTabOrderChangedEventArgs(window));
        EventHandler<RecentlyClosedTabsChangedEventArgs> recentlyClosedTabsChanged = (_, change) =>
            RecentlyClosedTabsChanged?.Invoke(
                this, new WorkspaceRecentlyClosedTabsChangedEventArgs(window, change));

        window.TabManager.TabAdded += added;
        window.TabManager.TabRemoved += removed;
        window.TabManager.ActiveTabChanged += activated;
        window.TabManager.TabOrderChanged += orderChanged;
        window.TabManager.RecentlyClosedTabsChanged += recentlyClosedTabsChanged;
        _windowSubscriptions.Add(window,
            new WindowSubscriptions(added, removed, activated, orderChanged, recentlyClosedTabsChanged));
    }

    private void UnsubscribeWindow(WorkspaceWindow window)
    {
        if (!_windowSubscriptions.Remove(window, out var subscriptions))
            return;

        window.TabManager.TabAdded -= subscriptions.TabAdded;
        window.TabManager.TabRemoved -= subscriptions.TabRemoved;
        window.TabManager.ActiveTabChanged -= subscriptions.ActiveTabChanged;
        window.TabManager.TabOrderChanged -= subscriptions.TabOrderChanged;
        window.TabManager.RecentlyClosedTabsChanged -= subscriptions.RecentlyClosedTabsChanged;
    }

    private (WorkspaceWindow Window, WorkspaceTab Tab)? FindByTabKey(string tabKey)
    {
        foreach (var window in _windows)
        {
            var tab = window.TabManager.Tabs.FirstOrDefault(existing =>
                string.Equals(existing.TabKey, tabKey, StringComparison.Ordinal));
            if (tab is not null)
                return (window, tab);
        }

        return null;
    }

    private WorkspaceWindow? FindWindow(string id) =>
        _windows.FirstOrDefault(window => string.Equals(window.Id, id, StringComparison.Ordinal));

    private static int IndexOf(TabManager manager, string tabId)
    {
        for (var index = 0; index < manager.Tabs.Count; index++)
        {
            if (string.Equals(manager.Tabs[index].Id, tabId, StringComparison.Ordinal))
                return index;
        }

        return -1;
    }

    private void SetActiveWindow(WorkspaceWindow window)
    {
        if (ReferenceEquals(ActiveWindow, window))
            return;

        ActiveWindow = window;
        ActiveWindowChanged?.Invoke(this, ActiveWindow);
    }
}
