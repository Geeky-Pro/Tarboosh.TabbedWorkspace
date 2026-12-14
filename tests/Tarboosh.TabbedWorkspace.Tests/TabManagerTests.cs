using Tarboosh.TabbedWorkspace;
using Tarboosh.TabbedWorkspace.Events;
using Tarboosh.TabbedWorkspace.Models;
using Xunit;

namespace Tarboosh.TabbedWorkspace.Tests;

public sealed class TabManagerTests
{
    [Fact]
    public void Add_ActivatesTabByDefault()
    {
        var manager = new TabManager();
        var tab = CreateTab("home");
        manager.Add(tab);
        Assert.Same(tab, manager.ActiveTab);
        Assert.Single(manager.Tabs);
    }

    [Fact]
    public void Add_RejectsDuplicateIds()
    {
        var manager = new TabManager();
        manager.Add(CreateTab("home"));
        Assert.Throws<InvalidOperationException>(() => manager.Add(CreateTab("home")));
    }

    [Fact]
    public void Activate_ChangesActiveTab()
    {
        var manager = new TabManager();
        manager.Add(CreateTab("home"));
        var settings = CreateTab("settings");
        manager.Add(settings, activate: false);
        Assert.True(manager.Activate("settings"));
        Assert.Same(settings, manager.ActiveTab);
    }

    [Fact]
    public void ClearActiveTab_PreservesTabsAndRaisesOneNullableActiveChange()
    {
        var manager = new TabManager();
        var first = CreateTab("first");
        var second = CreateTab("second");
        manager.Add(first);
        manager.Add(second, activate: false);
        var activeChanges = new List<WorkspaceTab?>();
        manager.ActiveTabChanged += (_, activeTab) => activeChanges.Add(activeTab);

        Assert.True(manager.ClearActiveTab());

        Assert.Null(manager.ActiveTab);
        Assert.Equal(new[] { first, second }, manager.Tabs);
        Assert.Single(activeChanges);
        Assert.Null(activeChanges[0]);
        Assert.False(manager.ClearActiveTab());
        Assert.Single(activeChanges);
    }

    [Fact]
    public void RemoveActiveTab_SelectsAdjacentTab()
    {
        var manager = new TabManager();
        var first = CreateTab("first");
        var second = CreateTab("second");
        manager.Add(first);
        manager.Add(second);
        Assert.True(manager.Remove("second"));
        Assert.Same(first, manager.ActiveTab);
        Assert.Single(manager.Tabs);
    }

    [Fact]
    public void Move_ReordersTabsWithoutChangingIdentity()
    {
        var manager = new TabManager();
        var first = CreateTab("first");
        var second = CreateTab("second");
        manager.Add(first);
        manager.Add(second, activate: false);
        Assert.True(manager.Move("second", 0));
        Assert.Same(second, manager.Tabs[0]);
        Assert.Same(first, manager.Tabs[1]);
    }

    [Fact]
    public void SetPinned_MovesPinnedTabsBeforeUnpinnedTabs()
    {
        var manager = new TabManager();
        var first = CreateTab("first");
        var second = CreateTab("second");
        var third = CreateTab("third");
        manager.Add(first);
        manager.Add(second, activate: false);
        manager.Add(third, activate: false);

        Assert.True(manager.SetPinned("third", true));

        Assert.Same(third, manager.Tabs[0]);
        Assert.True(third.IsPinned);
        Assert.Same(first, manager.Tabs[1]);
        Assert.Same(second, manager.Tabs[2]);
    }

    [Fact]
    public void Add_PinnedTabIsInsertedBeforeUnpinnedTabs()
    {
        var manager = new TabManager();
        manager.Add(CreateTab("first"));
        var pinned = new WorkspaceTab("pinned", "Pinned", "pinned", isPinned: true);

        manager.Add(pinned, activate: false);

        Assert.Same(pinned, manager.Tabs[0]);
        Assert.Same("first", manager.Tabs[1].Id);
    }

    [Fact]
    public void Move_CannotMoveTabAcrossPinnedBoundary()
    {
        var manager = new TabManager();
        manager.Add(new WorkspaceTab("pinned", "Pinned", "pinned", isPinned: true));
        manager.Add(CreateTab("normal"), activate: false);

        Assert.Throws<InvalidOperationException>(() => manager.Move("normal", 0));
    }

    [Fact]
    public void Remove_DoesNotCloseTabWhenCanCloseIsFalse()
    {
        var manager = new TabManager();
        var protectedTab = new WorkspaceTab("protected", "Protected", "protected", canClose: false);
        manager.Add(protectedTab);

        Assert.False(manager.Remove("protected"));
        Assert.Single(manager.Tabs);
        Assert.Same(protectedTab, manager.ActiveTab);
    }


    [Fact]
    public void ReopenLastClosed_RestoresTabIdentityPositionAndActivation()
    {
        var manager = new TabManager();
        var first = CreateTab("first");
        var closed = CreateTab("closed");
        var last = CreateTab("last");
        manager.Add(first);
        manager.Add(closed, activate: false);
        manager.Add(last, activate: false);

        Assert.True(manager.Remove("closed"));

        var reopened = manager.ReopenLastClosed();

        Assert.Same(closed, reopened);
        Assert.Same(closed, manager.Tabs[1]);
        Assert.Same(closed, manager.ActiveTab);
        Assert.Empty(manager.RecentlyClosedTabs);
    }

    [Fact]
    public async Task ReopenLastClosed_AcceptedDirtyCloseReopensAsCleanTab()
    {
        var manager = new TabManager();
        var dirty = CreateTab("dirty");
        dirty.HasUnsavedChanges = true;
        manager.Add(dirty);

        Assert.True(await manager.CloseAsync("dirty", (_, _) => ValueTask.FromResult(true)));
        Assert.False(dirty.HasUnsavedChanges);

        var reopened = manager.ReopenLastClosed();

        Assert.Same(dirty, reopened);
        Assert.False(reopened!.HasUnsavedChanges);
        Assert.Same(reopened, manager.ActiveTab);
    }

    [Fact]
    public void RecentlyClosedHistory_IsBoundedAndNewestFirst()
    {
        var manager = new TabManager { RecentlyClosedLimit = 2 };
        var first = CreateTab("first");
        var second = CreateTab("second");
        var third = CreateTab("third");
        manager.Add(first);
        manager.Add(second, activate: false);
        manager.Add(third, activate: false);

        Assert.True(manager.Remove("first"));
        Assert.True(manager.Remove("second"));
        Assert.True(manager.Remove("third"));

        Assert.Equal(new[] { third, second }, manager.RecentlyClosedTabs);
        Assert.Same(third, manager.ReopenLastClosed());
        Assert.Same(second, manager.ReopenLastClosed());
        Assert.Null(manager.ReopenLastClosed());
    }

    [Fact]
    public void RecentlyClosedLimit_RaisesEvictedTabsWhenANewCloseExceedsTheLimit()
    {
        var manager = new TabManager { RecentlyClosedLimit = 1 };
        var first = CreateTab("first");
        var second = CreateTab("second");
        manager.Add(first);
        manager.Add(second, activate: false);
        Assert.True(manager.Remove(first.Id));

        RecentlyClosedTabsChangedEventArgs? change = null;
        manager.RecentlyClosedTabsChanged += (_, args) => change = args;

        Assert.True(manager.Remove(second.Id));

        Assert.NotNull(change);
        Assert.Equal(RecentlyClosedTabsChangeReason.EvictedByLimit, change.Reason);
        Assert.Equal(new[] { first }, change.AffectedTabs);
        Assert.Equal(new[] { second }, manager.RecentlyClosedTabs);
    }

    [Fact]
    public void RecentlyClosedLimit_RaisesEveryEntryTrimmedWhenTheLimitIsReduced()
    {
        var manager = new TabManager { RecentlyClosedLimit = 3 };
        var first = CreateTab("first");
        var second = CreateTab("second");
        var third = CreateTab("third");
        manager.Add(first);
        manager.Add(second, activate: false);
        manager.Add(third, activate: false);
        Assert.True(manager.Remove(first.Id));
        Assert.True(manager.Remove(second.Id));
        Assert.True(manager.Remove(third.Id));

        RecentlyClosedTabsChangedEventArgs? change = null;
        manager.RecentlyClosedTabsChanged += (_, args) => change = args;
        manager.RecentlyClosedLimit = 1;

        Assert.NotNull(change);
        Assert.Equal(RecentlyClosedTabsChangeReason.EvictedByLimit, change.Reason);
        Assert.Equal(new[] { second, first }, change.AffectedTabs);
        Assert.Equal(new[] { third }, manager.RecentlyClosedTabs);
    }

    [Fact]
    public void ClearRecentlyClosed_RaisesAllAffectedTabs()
    {
        var manager = new TabManager();
        var first = CreateTab("first");
        var second = CreateTab("second");
        manager.Add(first);
        manager.Add(second, activate: false);
        Assert.True(manager.Remove(first.Id));
        Assert.True(manager.Remove(second.Id));

        RecentlyClosedTabsChangedEventArgs? change = null;
        manager.RecentlyClosedTabsChanged += (_, args) => change = args;

        Assert.True(manager.ClearRecentlyClosed());

        Assert.NotNull(change);
        Assert.Equal(RecentlyClosedTabsChangeReason.Cleared, change.Reason);
        Assert.Equal(new[] { second, first }, change.AffectedTabs);
        Assert.Empty(manager.RecentlyClosedTabs);
        Assert.False(manager.ClearRecentlyClosed());
    }

    [Fact]
    public void ReopenLastClosed_RaisesTheTabRemovedFromHistory()
    {
        var manager = new TabManager();
        var tab = CreateTab("reopen-event");
        manager.Add(tab);
        Assert.True(manager.Remove(tab.Id));

        RecentlyClosedTabsChangedEventArgs? change = null;
        manager.RecentlyClosedTabsChanged += (_, args) => change = args;

        Assert.Same(tab, manager.ReopenLastClosed());

        Assert.NotNull(change);
        Assert.Equal(RecentlyClosedTabsChangeReason.Reopened, change.Reason);
        Assert.Same(tab, Assert.Single(change.AffectedTabs));
        Assert.Empty(manager.RecentlyClosedTabs);
    }

    [Fact]
    public void RecentlyClosedLimit_ZeroClearsHistoryAndPublishesAffectedTabs()
    {
        var manager = new TabManager { RecentlyClosedLimit = 2 };
        var first = CreateTab("first");
        var second = CreateTab("second");
        manager.Add(first);
        manager.Add(second, activate: false);
        Assert.True(manager.Remove(first.Id));
        Assert.True(manager.Remove(second.Id));

        RecentlyClosedTabsChangedEventArgs? change = null;
        manager.RecentlyClosedTabsChanged += (_, args) => change = args;
        manager.RecentlyClosedLimit = 0;

        Assert.NotNull(change);
        Assert.Equal(RecentlyClosedTabsChangeReason.Cleared, change.Reason);
        Assert.Equal(new[] { second, first }, change.AffectedTabs);
        Assert.Empty(manager.RecentlyClosedTabs);
    }

    [Fact]
    public void RecentlyClosedLimit_ZeroDisablesHistory()
    {
        var manager = new TabManager { RecentlyClosedLimit = 0 };
        manager.Add(CreateTab("tab"));

        Assert.True(manager.Remove("tab"));

        Assert.Empty(manager.RecentlyClosedTabs);
        Assert.Null(manager.ReopenLastClosed());
    }

    [Fact]
    public void Add_WithReusedIdInvalidatesOlderClosedEntry()
    {
        var manager = new TabManager();
        manager.Add(CreateTab("same"));
        Assert.True(manager.Remove("same"));

        var closedTab = manager.RecentlyClosedTabs.Single();
        RecentlyClosedTabsChangedEventArgs? change = null;
        manager.RecentlyClosedTabsChanged += (_, args) => change = args;

        var replacement = CreateTab("same");
        manager.Add(replacement);

        Assert.NotNull(change);
        Assert.Equal(RecentlyClosedTabsChangeReason.InvalidatedByTabIdReuse, change.Reason);
        Assert.Same(closedTab, Assert.Single(change.AffectedTabs));
        Assert.Empty(manager.RecentlyClosedTabs);
        Assert.Null(manager.ReopenLastClosed());
        Assert.Same(replacement, manager.ActiveTab);
    }

    [Fact]
    public void ReopenLastClosed_PreservesPinnedFirstOrdering()
    {
        var manager = new TabManager();
        var pinned = new WorkspaceTab("pinned", "Pinned", "pinned", isPinned: true);
        var normal = CreateTab("normal");
        manager.Add(pinned);
        manager.Add(normal, activate: false);

        Assert.True(manager.Remove("pinned"));
        var anotherPinned = new WorkspaceTab("another-pinned", "Another", "another", isPinned: true);
        manager.Add(anotherPinned, activate: false);

        var reopened = manager.ReopenLastClosed();

        Assert.Same(pinned, reopened);
        Assert.Same(pinned, manager.Tabs[0]);
        Assert.Same(anotherPinned, manager.Tabs[1]);
        Assert.Same(normal, manager.Tabs[2]);
    }

    [Fact]
    public void ActiveTabRemovalBehavior_PreviousSelectsPreviousThenFallsForward()
    {
        var manager = new TabManager
        {
            ActiveTabRemovalBehavior = ActiveTabRemovalBehavior.Previous
        };
        var first = CreateTab("first");
        var second = CreateTab("second");
        var third = CreateTab("third");
        manager.Add(first);
        manager.Add(second);
        manager.Add(third);

        Assert.True(manager.Remove("third"));
        Assert.Same(second, manager.ActiveTab);
        Assert.True(manager.Remove("second"));
        Assert.Same(first, manager.ActiveTab);
        Assert.True(manager.Remove("first"));
        Assert.Null(manager.ActiveTab);
    }

    [Fact]
    public void ActiveTabRemovalBehavior_FirstAndNoneAreRespected()
    {
        var firstManager = new TabManager { ActiveTabRemovalBehavior = ActiveTabRemovalBehavior.First };
        var first = CreateTab("first");
        var second = CreateTab("second");
        firstManager.Add(first);
        firstManager.Add(second);
        Assert.True(firstManager.Remove(second.Id));
        Assert.Same(first, firstManager.ActiveTab);

        var noneManager = new TabManager { ActiveTabRemovalBehavior = ActiveTabRemovalBehavior.None };
        noneManager.Add(CreateTab("one"));
        noneManager.Add(CreateTab("two"));
        Assert.True(noneManager.Remove("two"));
        Assert.Null(noneManager.ActiveTab);
    }

    [Fact]
    public void ActiveTabRemovalBehavior_MostRecentlyUsedSelectsLastActivatedRemainingTab()
    {
        var manager = new TabManager
        {
            ActiveTabRemovalBehavior = ActiveTabRemovalBehavior.MostRecentlyUsed
        };
        var first = CreateTab("first");
        var second = CreateTab("second");
        var third = CreateTab("third");
        manager.Add(first);
        manager.Add(second, activate: false);
        manager.Add(third, activate: false);
        manager.Activate(second.Id);
        manager.Activate(first.Id);

        Assert.True(manager.Remove(first.Id));
        Assert.Same(second, manager.ActiveTab);
    }

    [Fact]
    public async Task CloseAllAsync_LeavesPinnedNonClosableTabsOpenLikeABrowser()
    {
        var manager = new TabManager();
        var pinned = new WorkspaceTab("pinned", "Home", "screen.home", isPinned: true, canClose: false)
        {
            HasUnsavedChanges = true
        };
        var regular = CreateTab("regular");
        manager.Add(pinned);
        manager.Add(regular);
        var promptCount = 0;

        Assert.True(await manager.CloseAllAsync((_, _) =>
        {
            promptCount++;
            return ValueTask.FromResult(true);
        }));

        Assert.Equal(0, promptCount);
        Assert.Same(pinned, Assert.Single(manager.Tabs));
        Assert.Same(pinned, manager.ActiveTab);
        Assert.DoesNotContain(regular, manager.Tabs);
        Assert.True(pinned.HasUnsavedChanges);
        Assert.False(await manager.CloseAsync(pinned.Id));
        Assert.False(manager.Remove(pinned.Id));
    }

    [Fact]
    public async Task CloseAllAsync_PreservesBatchOrderWhenRecentlyClosedLimitIsReached()
    {
        var manager = new TabManager { RecentlyClosedLimit = 1 };
        var first = CreateTab("first-close-all");
        var second = CreateTab("second-close-all");
        var third = CreateTab("third-close-all");
        manager.Add(first);
        manager.Add(second, activate: false);
        manager.Add(third, activate: false);
        RecentlyClosedTabsChangedEventArgs? change = null;
        manager.RecentlyClosedTabsChanged += (_, args) => change = args;

        Assert.True(await manager.CloseAllAsync());

        Assert.NotNull(change);
        Assert.Equal(RecentlyClosedTabsChangeReason.EvictedByLimit, change.Reason);
        Assert.Equal(new[] { third, second }, change.AffectedTabs);
        Assert.Same(first, Assert.Single(manager.RecentlyClosedTabs));
        Assert.Same(first, manager.ReopenLastClosed());
    }

    [Theory]
    [InlineData(ActiveTabRemovalBehavior.Next, "E")]
    [InlineData(ActiveTabRemovalBehavior.Previous, "C")]
    public async Task CloseAllAsync_SelectsAdjacentSurvivingTabAfterFiltering(
        ActiveTabRemovalBehavior behavior,
        string expectedActiveTabId)
    {
        var manager = new TabManager { ActiveTabRemovalBehavior = behavior };
        var tabs = new[]
        {
            new WorkspaceTab("A", "A", "demo.A", canClose: false),
            CreateTab("B"),
            new WorkspaceTab("C", "C", "demo.C", canClose: false),
            CreateTab("D"),
            new WorkspaceTab("E", "E", "demo.E", canClose: false),
            new WorkspaceTab("F", "F", "demo.F", canClose: false)
        };

        foreach (var tab in tabs)
            manager.Add(tab, activate: false);
        manager.Activate("D");

        Assert.True(await manager.CloseAllAsync());

        Assert.Equal(new[] { "A", "C", "E", "F" }, manager.Tabs.Select(tab => tab.Id));
        Assert.Equal(expectedActiveTabId, manager.ActiveTab?.Id);
    }

    [Fact]
    public async Task CloseAllAsync_PublishesHistoryEvictionsAfterTheTabCollectionIsCommitted()
    {
        var manager = new TabManager { RecentlyClosedLimit = 1 };
        var first = CreateTab("first-close-all");
        var second = CreateTab("second-close-all");
        manager.Add(first);
        manager.Add(second, activate: false);
        RecentlyClosedTabsChangedEventArgs? change = null;
        manager.RecentlyClosedTabsChanged += (_, args) =>
        {
            change = args;
            Assert.Empty(manager.Tabs);
        };

        Assert.True(await manager.CloseAllAsync());

        Assert.NotNull(change);
        Assert.Equal(RecentlyClosedTabsChangeReason.EvictedByLimit, change.Reason);
        Assert.Same(second, Assert.Single(change.AffectedTabs));
        Assert.Same(first, Assert.Single(manager.RecentlyClosedTabs));
    }

    [Fact]
    public async Task CloseAllAsync_RequiresEveryDirtyGuardBeforeRemovingAnyTab()
    {
        var manager = new TabManager();
        var clean = CreateTab("clean");
        var dirty = CreateTab("dirty");
        dirty.HasUnsavedChanges = true;
        manager.Add(clean);
        manager.Add(dirty, activate: false);

        var declined = await manager.CloseAllAsync((tab, _) =>
            ValueTask.FromResult(!ReferenceEquals(tab, dirty)));

        Assert.False(declined);
        Assert.Equal(2, manager.Tabs.Count);
        Assert.Same(clean, manager.Tabs[0]);
        Assert.Same(dirty, manager.Tabs[1]);

        var accepted = await manager.CloseAllAsync((_, _) => ValueTask.FromResult(true));
        Assert.True(accepted);
        Assert.Empty(manager.Tabs);
        Assert.Null(manager.ActiveTab);
        Assert.False(dirty.HasUnsavedChanges);
        Assert.Equal(2, manager.RecentlyClosedTabs.Count);
    }

    [Fact]
    public async Task CloseAllAsync_RevalidatesCollectionAfterGuardAwaits()
    {
        var manager = new TabManager();
        var dirty = CreateTab("dirty");
        dirty.HasUnsavedChanges = true;
        manager.Add(dirty);

        var closed = await manager.CloseAllAsync((_, _) =>
        {
            manager.Add(CreateTab("added-during-confirmation"));
            return ValueTask.FromResult(true);
        });

        Assert.False(closed);
        Assert.Equal(2, manager.Tabs.Count);
        Assert.Contains(dirty, manager.Tabs);
    }

    private static WorkspaceTab CreateTab(string id) => new(id, id, $"demo.{id}");
    [Fact]
    public async Task CloseAsync_ClosesCleanTabWithoutConfirmation()
    {
        var manager = new TabManager();
        manager.Add(CreateTab("clean"));

        var closed = await manager.CloseAsync("clean");

        Assert.True(closed);
        Assert.Empty(manager.Tabs);
    }

    [Fact]
    public async Task CloseAsync_RefusesDirtyTabWhenNoConfirmationHandlerExists()
    {
        var manager = new TabManager();
        var dirty = CreateTab("dirty");
        dirty.HasUnsavedChanges = true;
        manager.Add(dirty);

        var closed = await manager.CloseAsync("dirty");

        Assert.False(closed);
        Assert.Same(dirty, Assert.Single(manager.Tabs));
    }

    [Fact]
    public async Task CloseAsync_RespectsConfirmationResult()
    {
        var manager = new TabManager();
        var dirty = CreateTab("dirty");
        dirty.HasUnsavedChanges = true;
        manager.Add(dirty);
        var confirmationCalled = false;

        var declined = await manager.CloseAsync("dirty", (tab, _) =>
        {
            confirmationCalled = true;
            Assert.Same(dirty, tab);
            return ValueTask.FromResult(false);
        });

        Assert.True(confirmationCalled);
        Assert.False(declined);
        Assert.Same(dirty, Assert.Single(manager.Tabs));

        var accepted = await manager.CloseAsync("dirty", (_, _) => ValueTask.FromResult(true));

        Assert.True(accepted);
        Assert.Empty(manager.Tabs);
    }

    [Fact]
    public async Task CloseAsync_RevalidatesTabAfterAwaitingConfirmation()
    {
        var manager = new TabManager();
        var dirty = CreateTab("dirty");
        dirty.HasUnsavedChanges = true;
        manager.Add(dirty);

        var closed = await manager.CloseAsync("dirty", (tab, _) =>
        {
            tab.CanClose = false;
            return ValueTask.FromResult(true);
        });

        Assert.False(closed);
        Assert.Same(dirty, Assert.Single(manager.Tabs));
        Assert.False(dirty.CanClose);
    }

    [Fact]
    public async Task CloseAsync_RejectsNonCloseableTabWithoutCallingGuard()
    {
        var manager = new TabManager();
        var protectedTab = new WorkspaceTab("protected", "Protected", "protected", canClose: false);
        manager.Add(protectedTab);
        var guardCalled = false;

        var closed = await manager.CloseAsync("protected", (_, _) =>
        {
            guardCalled = true;
            return ValueTask.FromResult(true);
        });

        Assert.False(closed);
        Assert.False(guardCalled);
        Assert.Same(protectedTab, Assert.Single(manager.Tabs));
    }

    [Fact]
    public void Remove_DoesNotBypassUnsavedChangeGuard()
    {
        var manager = new TabManager();
        var dirty = CreateTab("dirty");
        dirty.HasUnsavedChanges = true;
        manager.Add(dirty);

        Assert.False(manager.Remove("dirty"));
        Assert.Same(dirty, Assert.Single(manager.Tabs));
    }

}
