using Tarboosh.TabbedWorkspace;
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
