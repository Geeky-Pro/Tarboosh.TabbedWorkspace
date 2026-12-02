using System.Runtime.ExceptionServices;
using System.Threading;
using Tarboosh.TabbedWorkspace;
using Tarboosh.TabbedWorkspace.Models;
using Tarboosh.UI.Controls;
using Xunit;

namespace Tarboosh.TabbedWorkspace.IntegrationTests;

public sealed class TabbedWorkspaceUiTests
{
    [Fact]
    public void TabHeader_TracksActiveTabChanges()
    {
        RunOnStaThread(() =>
        {
            var manager = new TabManager();
            var first = CreateTab("first");
            manager.Add(first);

            var header = new TabHeader
            {
                Tab = first,
                Manager = manager
            };

            Assert.True(header.IsActive);

            manager.Add(CreateTab("second"));

            Assert.False(header.IsActive);
            Assert.True(manager.Activate(first.Id));
            Assert.True(header.IsActive);
        });
    }

    [Fact]
    public void TabHeader_EnablesDropAndStartsWithoutInsertionIndicator()
    {
        RunOnStaThread(() =>
        {
            var header = new TabHeader();

            Assert.True(header.AllowDrop);
            Assert.False(header.IsDropTarget);
            Assert.False(header.IsDropAfter);
        });
    }

    [Fact]
    public void TabStrip_TracksManagerChangesAndReopenedTabs()
    {
        RunOnStaThread(() =>
        {
            var manager = new TabManager();
            var first = CreateTab("first");
            var second = CreateTab("second");
            manager.Add(first);

            var strip = new TabStrip { Manager = manager };

            Assert.Same(first, Assert.Single(strip.Tabs));

            manager.Add(second, activate: false);
            Assert.Equal(new[] { first, second }, strip.Tabs);

            Assert.True(manager.Remove(first.Id));
            Assert.Same(second, Assert.Single(strip.Tabs));

            var reopened = manager.ReopenLastClosed();

            Assert.Same(first, reopened);
            Assert.Equal(new[] { first, second }, strip.Tabs);
            Assert.Same(first, manager.ActiveTab);
        });
    }

    private static WorkspaceTab CreateTab(string id) => new(id, id, $"demo.{id}");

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
