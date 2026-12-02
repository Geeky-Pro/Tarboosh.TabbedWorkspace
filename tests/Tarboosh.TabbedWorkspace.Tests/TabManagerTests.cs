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

    private static WorkspaceTab CreateTab(string id) => new(id, id, $"demo.{id}");
}
