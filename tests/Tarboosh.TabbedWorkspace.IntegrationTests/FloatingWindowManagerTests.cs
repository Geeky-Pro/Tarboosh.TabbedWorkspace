using System.Runtime.ExceptionServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using Tarboosh.TabbedWorkspace;
using Tarboosh.TabbedWorkspace.Models;
using Tarboosh.UI;
using Xunit;

namespace Tarboosh.TabbedWorkspace.IntegrationTests;

public sealed class FloatingWindowManagerTests
{
    [Fact]
    public void TearOffTab_CreatesFloatingHostAndTransfersLogicalTab()
    {
        RunOnStaThread(() =>
        {
            var workspace = new WorkspaceManager();
            var primary = workspace.CreateWindow("main");
            var tab = new WorkspaceTab("orders", "Orders", "orders");
            primary.TabManager.Add(tab);
            var primaryHost = new Window();
            var floatingManager = new FloatingWindowManager(workspace, _ => new Window
            {
                Content = new TextBlock { Text = "Floating host" }
            });
            floatingManager.RegisterPrimaryWindow(primary.Id, primaryHost);

            var floatingHost = floatingManager.TearOffTab(primary.Id, tab.Id);

            var floatingWorkspace = Assert.Single(workspace.Windows, item => item.Id != primary.Id);
            Assert.Empty(primary.TabManager.Tabs);
            Assert.Same(tab, Assert.Single(floatingWorkspace.TabManager.Tabs));
            Assert.Same(floatingHost, floatingManager.GetWindow(floatingWorkspace.Id));
            Assert.True(floatingHost.IsVisible);

            floatingHost.Close();

            Assert.Same(tab, Assert.Single(primary.TabManager.Tabs));
            Assert.Single(workspace.Windows);
            Assert.Null(floatingManager.GetWindow(floatingWorkspace.Id));
        });
    }

    [Fact]
    public void ReattachTab_MovesTabToPrimaryAndKeepsEmptyFloatingHostOpen()
    {
        RunOnStaThread(() =>
        {
            var workspace = new WorkspaceManager();
            var primary = workspace.CreateWindow("main");
            var tab = new WorkspaceTab("customers", "Customers", "customers");
            primary.TabManager.Add(tab);
            var manager = new FloatingWindowManager(workspace, _ => new Window());
            manager.RegisterPrimaryWindow(primary.Id, new Window());

            var floatingHost = manager.TearOffTab(primary.Id, tab.Id);
            var floatingWorkspace = Assert.Single(workspace.Windows, item => item.Id != primary.Id);

            Assert.True(manager.ReattachTab(floatingWorkspace.Id, tab.Id));

            Assert.Same(tab, Assert.Single(primary.TabManager.Tabs));
            Assert.Empty(floatingWorkspace.TabManager.Tabs);
            Assert.Contains(workspace.Windows, item => item.Id == floatingWorkspace.Id);
            Assert.True(floatingHost.IsVisible);
            Assert.Same(floatingHost, manager.GetWindow(floatingWorkspace.Id));

            // The user may close the now-empty window explicitly.
            floatingHost.Close();
            Assert.Single(workspace.Windows);
            Assert.Null(manager.GetWindow(floatingWorkspace.Id));
        });
    }

    [Fact]
    public void TearOffTab_RejectsUnknownSourceTabWithoutCreatingWindow()
    {
        RunOnStaThread(() =>
        {
            var workspace = new WorkspaceManager();
            var primary = workspace.CreateWindow("main");
            var manager = new FloatingWindowManager(workspace, _ => new Window());
            manager.RegisterPrimaryWindow(primary.Id, new Window());

            Assert.Throws<ArgumentException>(() => manager.TearOffTab(primary.Id, "missing"));
            Assert.Single(workspace.Windows);
        });
    }

    [Fact]
    public void FloatingWindowClose_IsCancelledWhenPrimaryHasDuplicateTabId()
    {
        RunOnStaThread(() =>
        {
            var workspace = new WorkspaceManager();
            var primary = workspace.CreateWindow("main");
            var source = workspace.CreateWindow("source", activate: false);
            primary.TabManager.Add(new WorkspaceTab("duplicate", "Primary", "primary"));
            source.TabManager.Add(new WorkspaceTab("duplicate", "Floating", "floating"));
            var manager = new FloatingWindowManager(workspace, _ => new Window());
            manager.RegisterPrimaryWindow(primary.Id, new Window());

            var floatingHost = manager.TearOffTab(source.Id, "duplicate");
            // This test exercises the manager's preflight guard by inserting a conflicting
            // identity into the primary manager after the tear-off source has been moved away.
            primary.TabManager.Add(new WorkspaceTab("conflict", "Conflict", "conflict"));
            var floatingWorkspace = workspace.Windows.Single(item =>
                item.Id != primary.Id && item.Id != source.Id);
            floatingHost.Close();

            Assert.Contains(workspace.Windows, item => item.Id == floatingWorkspace.Id);
            Assert.Single(floatingWorkspace.TabManager.Tabs);
            Assert.True(floatingHost.IsVisible);
        });
    }

    private static void RunOnStaThread(Action action)
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        });

        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        if (failure is not null)
            ExceptionDispatchInfo.Capture(failure).Throw();
    }
}
