using Tarboosh.TabbedWorkspace;
using Tarboosh.TabbedWorkspace.Models;
using Tarboosh.TabbedWorkspace.Events;
using Xunit;

namespace Tarboosh.TabbedWorkspace.Tests;

public sealed class WorkspaceManagerTests
{
    [Fact]
    public void CreateWindow_RegistersAndActivatesFirstWindow()
    {
        var manager = new WorkspaceManager();
        var window = manager.CreateWindow("main");
        Assert.Single(manager.Windows);
        Assert.Same(window, manager.ActiveWindow);
        Assert.Equal("main", window.Id);
        Assert.NotNull(window.TabManager);
    }

    [Fact]
    public void CreateWindow_RejectsDuplicateIds()
    {
        var manager = new WorkspaceManager();
        manager.CreateWindow("main");
        Assert.Throws<InvalidOperationException>(() => manager.CreateWindow("main"));
    }

    [Fact]
    public void CreateWindow_CanAvoidChangingActiveWindow()
    {
        var manager = new WorkspaceManager();
        var first = manager.CreateWindow("first");
        var second = manager.CreateWindow("second", activate: false);
        Assert.Same(first, manager.ActiveWindow);
        Assert.Contains(second, manager.Windows);
    }

    [Fact]
    public void ActivateWindow_ReturnsFalseForUnknownWindow()
    {
        var manager = new WorkspaceManager();
        manager.CreateWindow("main");
        Assert.False(manager.ActivateWindow("missing"));
    }

    [Fact]
    public void RemoveWindow_RejectsNonEmptyWindow()
    {
        var manager = new WorkspaceManager();
        var window = manager.CreateWindow("main");
        window.TabManager.Add(CreateTab("home"));
        Assert.False(manager.RemoveWindow("main"));
        Assert.Contains(window, manager.Windows);
    }

    [Fact]
    public void RemoveActiveWindow_SelectsAdjacentWindow()
    {
        var manager = new WorkspaceManager();
        manager.CreateWindow("first");
        var second = manager.CreateWindow("second");
        manager.CreateWindow("third", activate: false);
        Assert.True(manager.RemoveWindow("second"));
        Assert.Same(manager.Windows[1], manager.ActiveWindow);
        Assert.NotSame(second, manager.ActiveWindow);
    }

    [Fact]
    public void RemoveFinalWindow_AllowsEmptyWorkspace()
    {
        var manager = new WorkspaceManager();
        manager.CreateWindow("only");
        Assert.True(manager.RemoveWindow("only"));
        Assert.Empty(manager.Windows);
        Assert.Null(manager.ActiveWindow);
    }

    [Fact]
    public void TransferTab_MovesSameTabInstanceAndPreservesState()
    {
        var manager = new WorkspaceManager();
        var source = manager.CreateWindow("source");
        var destination = manager.CreateWindow("destination", activate: false);
        var tab = CreateTab("orders");
        tab.State = new Dictionary<string, object> { ["page"] = 3 };
        source.TabManager.Add(tab);

        Assert.True(manager.TransferTab("source", "destination", "orders"));
        Assert.Empty(source.TabManager.Tabs);
        Assert.Same(tab, destination.TabManager.Tabs.Single());
        Assert.Same(tab, destination.TabManager.ActiveTab);
        Assert.Equal(3, ((Dictionary<string, object>)destination.TabManager.ActiveTab!.State!)["page"]);
    }

    [Fact]
    public void TransferTab_ReturnsFalseWhenSourceOrDestinationIsMissing()
    {
        var manager = new WorkspaceManager();
        var source = manager.CreateWindow("source");
        source.TabManager.Add(CreateTab("home"));
        Assert.False(manager.TransferTab("missing", "source", "home"));
        Assert.False(manager.TransferTab("source", "missing", "home"));
        Assert.Single(source.TabManager.Tabs);
    }

    [Fact]
    public void TransferTab_ReturnsFalseForSameWindowOrMissingTab()
    {
        var manager = new WorkspaceManager();
        var window = manager.CreateWindow("main");
        window.TabManager.Add(CreateTab("home"));
        Assert.False(manager.TransferTab("main", "main", "home"));
        Assert.False(manager.TransferTab("main", "main", "missing"));
        Assert.Single(window.TabManager.Tabs);
    }

    [Fact]
    public void TransferTab_RejectsInvalidDestinationIndexWithoutMutatingSource()
    {
        var manager = new WorkspaceManager();
        var source = manager.CreateWindow("source");
        manager.CreateWindow("destination");
        source.TabManager.Add(CreateTab("home"));

        Assert.Throws<ArgumentOutOfRangeException>(
            () => manager.TransferTab("source", "destination", "home", destinationIndex: 1));
        Assert.Single(source.TabManager.Tabs);
    }

    [Fact]
    public void TransferTab_PublishesWorkspaceEventAfterTransferIsCommitted()
    {
        var manager = new WorkspaceManager();
        var source = manager.CreateWindow("source");
        var destination = manager.CreateWindow("destination");
        var tab = CreateTab("home");
        source.TabManager.Add(tab);
        var eventRaised = false;

        manager.TabTransferred += (_, args) =>
        {
            eventRaised = true;
            Assert.Same(tab, args.Tab);
            Assert.Empty(source.TabManager.Tabs);
            Assert.Same(tab, Assert.Single(destination.TabManager.Tabs));
            Assert.Equal(0, args.SourceIndex);
            Assert.Equal(0, args.DestinationIndex);
        };

        Assert.True(manager.TransferTab("source", "destination", "home"));
        Assert.True(eventRaised);
    }

    [Fact]
    public void TransferTab_LeavesCollectionsConsistentWhenObserverThrows()
    {
        var manager = new WorkspaceManager();
        var source = manager.CreateWindow("source");
        var destination = manager.CreateWindow("destination");
        var tab = CreateTab("home");
        source.TabManager.Add(tab);
        destination.TabManager.TabAdded += (_, _) => throw new InvalidOperationException("Observer failure.");

        Assert.Throws<InvalidOperationException>(
            () => manager.TransferTab("source", "destination", "home"));
        Assert.Empty(source.TabManager.Tabs);
        Assert.Same(tab, Assert.Single(destination.TabManager.Tabs));
    }

    [Fact]
    public void OpenTab_DefaultsTabKeyToInstanceIdAndAllowsMultipleInstances()
    {
        var workspace = new WorkspaceManager();
        var main = workspace.CreateWindow("main");
        var secondary = workspace.CreateWindow("secondary", activate: false);
        var first = new WorkspaceTab("tab-1", "First", "screen.document", tabKey: "document:42");
        var second = new WorkspaceTab("tab-2", "Second", "screen.document", tabKey: "document:42");

        var firstResult = workspace.OpenTab(main.Id, first);
        var secondResult = workspace.OpenTab(secondary.Id, second);

        Assert.Equal("tab-1", CreateTab("tab-1").TabKey);
        Assert.Equal(WorkspaceTabOpenStatus.Added, firstResult.Status);
        Assert.Equal(WorkspaceTabOpenStatus.Added, secondResult.Status);
        Assert.Equal(2, workspace.Windows.Sum(window => window.TabManager.Tabs.Count));
    }

    [Fact]
    public void OpenTab_ActivateExistingReusesTabAndActivatesItsWindow()
    {
        var workspace = new WorkspaceManager { DuplicatePolicy = DuplicateTabPolicy.ActivateExisting };
        var main = workspace.CreateWindow("main");
        var secondary = workspace.CreateWindow("secondary", activate: false);
        var existing = new WorkspaceTab("existing", "Existing", "screen.document", tabKey: "document:42");
        workspace.OpenTab(main.Id, existing);

        var requested = new WorkspaceTab("requested", "Requested", "screen.document", tabKey: "document:42");
        var result = workspace.OpenTab(secondary.Id, requested);

        Assert.Equal(WorkspaceTabOpenStatus.ActivatedExisting, result.Status);
        Assert.Same(existing, result.Tab);
        Assert.Same(main, result.Window);
        Assert.Same(main, workspace.ActiveWindow);
        Assert.Same(existing, main.TabManager.ActiveTab);
        Assert.Empty(secondary.TabManager.Tabs);
    }

    [Fact]
    public void OpenTab_RejectDuplicateReturnsRejectedWithoutMutatingTarget()
    {
        var workspace = new WorkspaceManager { DuplicatePolicy = DuplicateTabPolicy.RejectDuplicate };
        var main = workspace.CreateWindow("main");
        var secondary = workspace.CreateWindow("secondary", activate: false);
        workspace.OpenTab(main.Id, new WorkspaceTab("existing", "Existing", "screen.document", tabKey: "document:42"));

        var requested = new WorkspaceTab("requested", "Requested", "screen.document", tabKey: "document:42");
        var result = workspace.OpenTab(secondary.Id, requested);

        Assert.Equal(WorkspaceTabOpenStatus.Rejected, result.Status);
        Assert.Same(requested, result.Tab);
        Assert.Empty(secondary.TabManager.Tabs);
        Assert.Single(main.TabManager.Tabs);
    }

    [Fact]
    public void OpenTab_FactoryIsSkippedForExistingDuplicatesAndHonorsPerCallPolicy()
    {
        var workspace = new WorkspaceManager { DuplicatePolicy = DuplicateTabPolicy.RejectDuplicate };
        var main = workspace.CreateWindow("main");
        var secondary = workspace.CreateWindow("secondary", activate: false);
        var existing = new WorkspaceTab("existing", "Existing", "screen.document", tabKey: "document:42");
        workspace.OpenTab(main.Id, existing);

        var factoryCalls = 0;
        WorkspaceTab CreateRequestedTab()
        {
            factoryCalls++;
            return new WorkspaceTab($"requested-{factoryCalls}", "Requested", "screen.document", tabKey: "document:42");
        }

        var defaultRejected = workspace.OpenTab(
            secondary.Id, "document:42", CreateRequestedTab);

        Assert.Equal(WorkspaceTabOpenStatus.Rejected, defaultRejected.Status);
        Assert.Same(existing, defaultRejected.Tab);
        Assert.Equal(0, factoryCalls);

        var activated = workspace.OpenTab(
            secondary.Id, "document:42", CreateRequestedTab,
            policyOverride: DuplicateTabPolicy.ActivateExisting);

        Assert.Equal(WorkspaceTabOpenStatus.ActivatedExisting, activated.Status);
        Assert.Same(existing, activated.Tab);
        Assert.Same(main, activated.Window);
        Assert.Same(main, workspace.ActiveWindow);
        Assert.Equal(0, factoryCalls);

        var rejected = workspace.OpenTab(
            secondary.Id, "document:42", CreateRequestedTab,
            policyOverride: DuplicateTabPolicy.RejectDuplicate);

        Assert.Equal(WorkspaceTabOpenStatus.Rejected, rejected.Status);
        Assert.Same(existing, rejected.Tab);
        Assert.Same(main, rejected.Window);
        Assert.Equal(0, factoryCalls);

        var added = workspace.OpenTab(
            secondary.Id, "document:42", CreateRequestedTab,
            policyOverride: DuplicateTabPolicy.AllowMultiple);

        Assert.Equal(WorkspaceTabOpenStatus.Added, added.Status);
        Assert.Equal(1, factoryCalls);
        Assert.Same(added.Tab, Assert.Single(secondary.TabManager.Tabs));
        Assert.Equal(DuplicateTabPolicy.RejectDuplicate, workspace.DuplicatePolicy);
    }

    [Fact]
    public void OpenTab_FactoryExceptionOrTabKeyMismatchLeavesWorkspaceUnchanged()
    {
        var workspace = new WorkspaceManager();
        var window = workspace.CreateWindow("main");
        var factoryCalls = 0;

        Assert.Throws<InvalidOperationException>(() =>
            workspace.OpenTab(window.Id, "screen:exception", () =>
            {
                factoryCalls++;
                throw new InvalidOperationException("Factory failure.");
            }));

        Assert.Equal(1, factoryCalls);
        Assert.Empty(window.TabManager.Tabs);

        Assert.Throws<InvalidOperationException>(() =>
            workspace.OpenTab(window.Id, "screen:expected", () =>
            {
                factoryCalls++;
                return new WorkspaceTab("wrong-key", "Wrong", "screen.actual", tabKey: "screen:actual");
            }));

        Assert.Equal(2, factoryCalls);
        Assert.Empty(window.TabManager.Tabs);
        Assert.Equal(DuplicateTabPolicy.AllowMultiple, workspace.DuplicatePolicy);
    }

    [Fact]
    public void TransferTab_RejectsDestinationTabKeyDuplicateWhenPolicyRequiresUniqueness()
    {
        var workspace = new WorkspaceManager { DuplicatePolicy = DuplicateTabPolicy.RejectDuplicate };
        var source = workspace.CreateWindow("source");
        var destination = workspace.CreateWindow("destination", activate: false);
        var moving = new WorkspaceTab("moving", "Moving", "screen.document", tabKey: "document:42");
        var existing = new WorkspaceTab("existing", "Existing", "screen.document", tabKey: "document:42");
        source.TabManager.Add(moving);
        destination.TabManager.Add(existing);

        Assert.False(workspace.TransferTab("source", "destination", moving.Id));
        Assert.Same(moving, Assert.Single(source.TabManager.Tabs));
        Assert.Same(existing, Assert.Single(destination.TabManager.Tabs));
    }

    [Fact]
    public void OpenTab_RejectsSameTabInstanceInDifferentWorkspaceWindow()
    {
        var workspace = new WorkspaceManager();
        var main = workspace.CreateWindow("main");
        var secondary = workspace.CreateWindow("secondary", activate: false);
        var tab = CreateTab("shared");
        workspace.OpenTab(main.Id, tab);

        Assert.Throws<InvalidOperationException>(() => workspace.OpenTab(secondary.Id, tab));
        Assert.Empty(secondary.TabManager.Tabs);
    }

    [Fact]
    public async Task CloseWindowAsync_ClosesCleanNonClosablePinnedTabDuringShutdown()
    {
        var workspace = new WorkspaceManager();
        var window = workspace.CreateWindow("main");
        var pinned = new WorkspaceTab("home", "Home", "screen.home", isPinned: true, canClose: false);
        window.TabManager.Add(pinned);

        var closed = await workspace.CloseWindowAsync(window.Id);

        Assert.True(closed);
        Assert.Empty(workspace.Windows);
        Assert.Empty(window.TabManager.Tabs);
    }

    [Fact]
    public async Task CloseWindowAsync_AsksBeforeDiscardingDirtyNonClosableTab()
    {
        var workspace = new WorkspaceManager();
        var window = workspace.CreateWindow("main");
        var pinned = new WorkspaceTab("home", "Home", "screen.home", isPinned: true, canClose: false)
        {
            HasUnsavedChanges = true
        };
        window.TabManager.Add(pinned);
        WorkspaceTab? promptedTab = null;

        var closed = await workspace.CloseWindowAsync(window.Id, (tab, _) =>
        {
            promptedTab = tab;
            return ValueTask.FromResult(false);
        });

        Assert.False(closed);
        Assert.Same(pinned, promptedTab);
        Assert.Same(window, Assert.Single(workspace.Windows));
        Assert.Same(pinned, Assert.Single(window.TabManager.Tabs));
        Assert.True(pinned.HasUnsavedChanges);
    }

    [Fact]
    public async Task CloseAllWindowsAsync_ClosesCleanNonClosablePinnedTabsDuringShutdown()
    {
        var workspace = new WorkspaceManager();
        var primary = workspace.CreateWindow("primary");
        var floating = workspace.CreateWindow("floating", activate: false);
        var primaryPinned = new WorkspaceTab("home", "Home", "screen.home", isPinned: true, canClose: false);
        var floatingPinned = new WorkspaceTab("tools", "Tools", "screen.tools", isPinned: true, canClose: false);
        primary.TabManager.Add(primaryPinned);
        floating.TabManager.Add(floatingPinned);

        var closed = await workspace.CloseAllWindowsAsync();

        Assert.True(closed);
        Assert.Empty(workspace.Windows);
        Assert.Empty(primary.TabManager.Tabs);
        Assert.Empty(floating.TabManager.Tabs);
    }

    [Fact]
    public async Task CloseAllWindowsAsync_AsksBeforeDiscardingDirtyNonClosableTab()
    {
        var workspace = new WorkspaceManager();
        var window = workspace.CreateWindow("main");
        var pinned = new WorkspaceTab("home", "Home", "screen.home", isPinned: true, canClose: false)
        {
            HasUnsavedChanges = true
        };
        window.TabManager.Add(pinned);
        var promptCount = 0;

        var closed = await workspace.CloseAllWindowsAsync((tab, _) =>
        {
            Assert.Same(pinned, tab);
            promptCount++;
            return ValueTask.FromResult(false);
        });

        Assert.False(closed);
        Assert.Equal(1, promptCount);
        Assert.Same(window, Assert.Single(workspace.Windows));
        Assert.Same(pinned, Assert.Single(window.TabManager.Tabs));
        Assert.True(pinned.HasUnsavedChanges);
    }

    [Fact]
    public async Task CloseWindowAsync_DeclinedGuardLeavesWindowAndTabsUntouched()
    {
        var workspace = new WorkspaceManager();
        var window = workspace.CreateWindow("main");
        var dirty = CreateTab("dirty");
        dirty.HasUnsavedChanges = true;
        window.TabManager.Add(dirty);

        var closed = await workspace.CloseWindowAsync(
            window.Id,
            (_, _) => ValueTask.FromResult(false));

        Assert.False(closed);
        Assert.Contains(window, workspace.Windows);
        Assert.Same(dirty, Assert.Single(window.TabManager.Tabs));
    }

    [Fact]
    public async Task CloseAllWindowsAsync_IsAtomicWhenAnyWindowDeclines()
    {
        var workspace = new WorkspaceManager();
        var first = workspace.CreateWindow("first");
        var second = workspace.CreateWindow("second", activate: false);
        var firstDirty = CreateTab("first-dirty");
        var secondDirty = CreateTab("second-dirty");
        firstDirty.HasUnsavedChanges = true;
        secondDirty.HasUnsavedChanges = true;
        first.TabManager.Add(firstDirty);
        second.TabManager.Add(secondDirty, activate: false);

        var calls = 0;
        var closed = await workspace.CloseAllWindowsAsync((tab, _) =>
        {
            calls++;
            return ValueTask.FromResult(!ReferenceEquals(tab, secondDirty));
        });

        Assert.False(closed);
        Assert.Equal(2, calls);
        Assert.Equal(2, workspace.Windows.Count);
        Assert.Same(firstDirty, Assert.Single(first.TabManager.Tabs));
        Assert.Same(secondDirty, Assert.Single(second.TabManager.Tabs));
    }

    [Fact]
    public async Task CloseAllWindowsAsync_CommitsAllWindowsAfterEveryGuardPasses()
    {
        var workspace = new WorkspaceManager();
        var first = workspace.CreateWindow("first");
        var second = workspace.CreateWindow("second", activate: false);
        var firstDirty = CreateTab("first-dirty");
        var secondDirty = CreateTab("second-dirty");
        firstDirty.HasUnsavedChanges = true;
        secondDirty.HasUnsavedChanges = true;
        first.TabManager.Add(firstDirty);
        second.TabManager.Add(secondDirty, activate: false);

        var closed = await workspace.CloseAllWindowsAsync((_, _) => ValueTask.FromResult(true));

        Assert.True(closed);
        Assert.Empty(workspace.Windows);
        Assert.Null(workspace.ActiveWindow);
        Assert.Empty(first.TabManager.Tabs);
        Assert.Empty(second.TabManager.Tabs);
    }

    [Fact]
    public void WorkspaceLifecycleEvents_ForwardTabOpenCloseActivationAndOrderChanges()
    {
        var workspace = new WorkspaceManager();
        var window = workspace.CreateWindow("main");
        var opened = new List<WorkspaceTabEventArgs>();
        var closed = new List<WorkspaceTabEventArgs>();
        var activated = new List<WorkspaceTabActivationChangedEventArgs>();
        var orderChanges = new List<WorkspaceTabOrderChangedEventArgs>();
        workspace.TabOpened += (_, args) => opened.Add(args);
        workspace.TabClosed += (_, args) => closed.Add(args);
        workspace.TabActivated += (_, args) => activated.Add(args);
        workspace.TabOrderChanged += (_, args) => orderChanges.Add(args);

        var first = CreateTab("first");
        var second = CreateTab("second");
        window.TabManager.Add(first);
        window.TabManager.Add(second, activate: false);
        window.TabManager.Activate(second.Id);
        window.TabManager.SetPinned(second.Id, true);
        window.TabManager.Remove(second.Id);

        Assert.Equal(2, opened.Count);
        Assert.All(opened, args => Assert.Same(window, args.Window));
        Assert.Contains(activated, args => ReferenceEquals(args.Tab, first));
        Assert.Contains(activated, args => ReferenceEquals(args.Tab, second));
        Assert.Single(closed);
        Assert.Same(second, closed[0].Tab);
        Assert.Same(window, closed[0].Window);
        Assert.Equal(2, orderChanges.Count);
        Assert.All(orderChanges, args => Assert.Same(window, args.Window));
    }

    [Fact]
    public void RecentlyClosedTabsChanged_IsForwardedWithWindowAndUnsubscribedWhenRemoved()
    {
        var workspace = new WorkspaceManager();
        var window = workspace.CreateWindow("main");
        window.TabManager.RecentlyClosedLimit = 1;
        var first = CreateTab("first-history");
        var second = CreateTab("second-history");
        window.TabManager.Add(first);
        window.TabManager.Add(second, activate: false);

        var changes = new List<WorkspaceRecentlyClosedTabsChangedEventArgs>();
        workspace.RecentlyClosedTabsChanged += (_, args) => changes.Add(args);

        Assert.True(window.TabManager.Remove(first.Id));
        Assert.True(window.TabManager.Remove(second.Id));

        var change = Assert.Single(changes);
        Assert.Same(window, change.Window);
        Assert.Equal(RecentlyClosedTabsChangeReason.EvictedByLimit, change.Reason);
        Assert.Same(first, Assert.Single(change.AffectedTabs));

        Assert.True(workspace.RemoveWindow(window.Id));
        Assert.True(window.TabManager.ClearRecentlyClosed());
        Assert.Single(changes);
    }

    [Fact]
    public void TransferTab_InvalidatesDestinationRecentlyClosedEntryWhenIncomingTabReusesItsId()
    {
        var workspace = new WorkspaceManager();
        var source = workspace.CreateWindow("source");
        var destination = workspace.CreateWindow("destination", activate: false);
        var closedTab = CreateTab("reused-transfer-id");
        destination.TabManager.Add(closedTab);
        Assert.True(destination.TabManager.Remove(closedTab.Id));

        var incomingTab = CreateTab("reused-transfer-id");
        source.TabManager.Add(incomingTab);

        WorkspaceRecentlyClosedTabsChangedEventArgs? change = null;
        workspace.RecentlyClosedTabsChanged += (_, args) =>
        {
            change = args;
            Assert.Contains(incomingTab, destination.TabManager.Tabs);
            Assert.Empty(destination.TabManager.RecentlyClosedTabs);
        };

        Assert.True(workspace.TransferTab(source.Id, destination.Id, incomingTab.Id));

        Assert.NotNull(change);
        Assert.Same(destination, change.Window);
        Assert.Equal(RecentlyClosedTabsChangeReason.InvalidatedByTabIdReuse, change.Reason);
        Assert.Same(closedTab, Assert.Single(change.AffectedTabs));
        Assert.Same(incomingTab, Assert.Single(destination.TabManager.Tabs));
        Assert.Empty(destination.TabManager.RecentlyClosedTabs);
    }

    [Fact]
    public void WorkspaceLifecycleEvents_ForwardTransferAndUnsubscribeRemovedWindows()
    {
        var workspace = new WorkspaceManager();
        var source = workspace.CreateWindow("source");
        var destination = workspace.CreateWindow("destination", activate: false);
        var tab = CreateTab("moving");
        source.TabManager.Add(tab);

        var opened = new List<WorkspaceTabEventArgs>();
        var closed = new List<WorkspaceTabEventArgs>();
        var transfers = 0;
        workspace.TabOpened += (_, args) => opened.Add(args);
        workspace.TabClosed += (_, args) => closed.Add(args);
        workspace.TabTransferred += (_, _) => transfers++;

        Assert.True(workspace.TransferTab(source.Id, destination.Id, tab.Id));
        Assert.Contains(closed, args => ReferenceEquals(args.Window, source) && ReferenceEquals(args.Tab, tab));
        Assert.Contains(opened, args => ReferenceEquals(args.Window, destination) && ReferenceEquals(args.Tab, tab));
        Assert.Equal(1, transfers);

        Assert.True(workspace.RemoveWindow(source.Id));
        source.TabManager.Add(CreateTab("local-only"));
        Assert.DoesNotContain(opened, args => args.Window.Id == source.Id && args.Tab.Id == "local-only");
    }

    [Fact]
    public async Task CloseAllWindowsAsync_PublishesTabClosedEventsBeforeWindowRemoval()
    {
        var workspace = new WorkspaceManager();
        var window = workspace.CreateWindow("main");
        var tab = CreateTab("tab");
        window.TabManager.Add(tab);
        var closed = new List<WorkspaceTabEventArgs>();
        var removedWindows = new List<WorkspaceWindow>();
        workspace.TabClosed += (_, args) => closed.Add(args);
        workspace.WindowRemoved += (_, removed) => removedWindows.Add(removed);

        Assert.True(await workspace.CloseAllWindowsAsync());

        Assert.Single(closed);
        Assert.Same(window, closed[0].Window);
        Assert.Same(tab, closed[0].Tab);
        Assert.Single(removedWindows);
        Assert.Same(window, removedWindows[0]);
    }

    private static WorkspaceTab CreateTab(string id) => new(id, id, $"demo.{id}");
    [Fact]
    public void TransferTab_InvalidPinnedInsertion_DoesNotDetachSourceTab()
    {
        var workspace = new WorkspaceManager();
        var source = workspace.CreateWindow("source");
        var destination = workspace.CreateWindow("destination");
        var normal = new WorkspaceTab("normal", "Normal", "normal");
        var pinned = new WorkspaceTab("pinned", "Pinned", "pinned", isPinned: true);
        source.TabManager.Add(pinned);
        destination.TabManager.Add(normal);

        Assert.Throws<InvalidOperationException>(() =>
            workspace.TransferTab("source", "destination", "pinned", destinationIndex: 1));

        Assert.Single(source.TabManager.Tabs);
        Assert.Same(pinned, source.TabManager.Tabs[0]);
        Assert.Single(destination.TabManager.Tabs);
        Assert.Same(normal, destination.TabManager.Tabs[0]);
    }

    [Fact]
    public void TransferTab_PinnedTabUsesPinnedSectionByDefault()
    {
        var workspace = new WorkspaceManager();
        var source = workspace.CreateWindow("source");
        var destination = workspace.CreateWindow("destination");
        var existingPinned = new WorkspaceTab("pinned-existing", "Pinned Existing", "pinned", isPinned: true);
        var normal = CreateTab("normal");
        var incomingPinned = new WorkspaceTab("pinned-incoming", "Pinned Incoming", "pinned", isPinned: true);
        destination.TabManager.Add(existingPinned);
        destination.TabManager.Add(normal, activate: false);
        source.TabManager.Add(incomingPinned);

        Assert.True(workspace.TransferTab("source", "destination", incomingPinned.Id));

        Assert.Same(existingPinned, destination.TabManager.Tabs[0]);
        Assert.Same(incomingPinned, destination.TabManager.Tabs[1]);
        Assert.Same(normal, destination.TabManager.Tabs[2]);
    }

}
