using System.Runtime.ExceptionServices;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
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

    [Fact]
    public void TabStrip_RtlFlowDirectionPlacesFirstTabOnTheRightAndNewTabAtTheLeftEdge()
    {
        RunOnStaThread(() =>
        {
            var manager = new TabManager();
            var first = CreateTab("first");
            var second = CreateTab("second");
            manager.Add(first);
            manager.Add(second, activate: false);

            var strip = new TabStrip
            {
                Manager = manager,
                FlowDirection = FlowDirection.RightToLeft,
                Width = 560,
                Height = 44
            };
            var window = new Window
            {
                Content = strip,
                FlowDirection = FlowDirection.RightToLeft,
                Width = 560,
                Height = 90,
                ShowInTaskbar = false,
                WindowStyle = WindowStyle.ToolWindow
            };

            try
            {
                window.Show();
                window.UpdateLayout();

                var headers = FindVisualChildren<TabHeader>(strip).ToArray();
                Assert.Equal(2, headers.Length);

                var firstX = headers.Single(header => ReferenceEquals(header.Tab, first))
                    .TransformToAncestor(window).Transform(new Point(0, 0)).X;
                var secondX = headers.Single(header => ReferenceEquals(header.Tab, second))
                    .TransformToAncestor(window).Transform(new Point(0, 0)).X;
                Assert.True(firstX > secondX, "The first logical tab should occupy the right side in RTL.");

                var newTabButton = FindVisualChildren<Button>(strip)
                    .Single(button => AutomationProperties.GetName(button) == "New tab");
                var newTabX = newTabButton.TransformToAncestor(window).Transform(new Point(0, 0)).X;
                Assert.True(newTabX < secondX, "The New Tab button should sit to the left of the RTL tab group.");
            }
            finally
            {
                window.Close();
            }
        });
    }

    [Fact]
    public void TabHeader_RtlLayoutPlacesCloseButtonToTheLeftOfItsTitle()
    {
        RunOnStaThread(() =>
        {
            var manager = new TabManager();
            var tab = CreateTab("rtl");
            manager.Add(tab);
            var header = new TabHeader
            {
                Tab = tab,
                Manager = manager,
                FlowDirection = FlowDirection.RightToLeft
            };
            var window = new Window
            {
                Content = header,
                FlowDirection = FlowDirection.RightToLeft,
                Width = 260,
                Height = 60,
                ShowInTaskbar = false,
                WindowStyle = WindowStyle.ToolWindow
            };

            try
            {
                window.Show();
                window.UpdateLayout();

                var buttons = FindVisualChildren<Button>(header).ToArray();
                Assert.Equal(2, buttons.Length);
                var titleX = buttons[0].TransformToAncestor(window).Transform(new Point(0, 0)).X;
                var closeX = buttons[1].TransformToAncestor(window).Transform(new Point(0, 0)).X;
                Assert.True(closeX < titleX, "The close button should be on the left side of the title in RTL.");
            }
            finally
            {
                window.Close();
            }
        });
    }

    private static IEnumerable<T> FindVisualChildren<T>(DependencyObject parent) where T : DependencyObject
    {
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(parent); index++)
        {
            var child = VisualTreeHelper.GetChild(parent, index);
            if (child is T match)
                yield return match;

            foreach (var descendant in FindVisualChildren<T>(child))
                yield return descendant;
        }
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
