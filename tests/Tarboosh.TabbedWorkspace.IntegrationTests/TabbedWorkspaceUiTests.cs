using System.Runtime.ExceptionServices;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Input;
using System.Windows.Threading;
using System.Threading;
using Tarboosh.TabbedWorkspace;
using Tarboosh.TabbedWorkspace.Models;
using Tarboosh.UI;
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

    [Fact]
    public void TabHeader_CloseButtonAndSeparatorFollowClosableActiveAndHoverStates()
    {
        RunOnStaThread(() =>
        {
            var manager = new TabManager();
            var tab = CreateTab("close-state");
            tab.CanClose = false;
            manager.Add(tab);

            var header = new TabHeader { Tab = tab, Manager = manager };
            var window = new Window
            {
                Content = header,
                Width = 260,
                Height = 64,
                ShowInTaskbar = false,
                WindowStyle = WindowStyle.ToolWindow
            };

            try
            {
                window.Show();
                window.UpdateLayout();
                header.RaiseEvent(new MouseEventArgs(Mouse.PrimaryDevice, 0)
                {
                    RoutedEvent = Mouse.MouseLeaveEvent
                });

                var close = FindVisualChildren<Button>(header)
                    .Single(button => AutomationProperties.GetName(button) == "Close tab");
                Assert.True(header.IsActive);
                Assert.False(header.IsHeaderHovered);
                Assert.Equal(Visibility.Collapsed, close.Visibility);

                tab.CanClose = true;
                Assert.Equal(Visibility.Visible, close.Visibility);
                Assert.True(close.IsEnabled);

                manager.Add(CreateTab("second-close-state"));
                Assert.False(header.IsActive);
                Assert.Equal(Visibility.Collapsed, close.Visibility);

                header.RaiseEvent(new MouseEventArgs(Mouse.PrimaryDevice, 0)
                {
                    RoutedEvent = Mouse.MouseEnterEvent
                });
                Assert.True(header.IsHeaderHovered);
                Assert.Equal(Visibility.Visible, close.Visibility);

                tab.CanClose = false;
                Assert.Equal(Visibility.Collapsed, close.Visibility);
            }
            finally
            {
                window.Close();
            }
        });
    }

    [Fact]
    public void TabStrip_ShowsSeparatorsOnlyBetweenInactiveUnhoveredNeighbors()
    {
        RunOnStaThread(() =>
        {
            var manager = new TabManager();
            var first = CreateTab("separator-first");
            var second = CreateTab("separator-second");
            var third = CreateTab("separator-third");
            manager.Add(first);
            manager.Add(second, activate: false);
            manager.Add(third, activate: false);

            var strip = new TabStrip { Manager = manager, Width = 520, Height = 48 };
            var window = new Window
            {
                Content = strip,
                Width = 560,
                Height = 100,
                ShowInTaskbar = false,
                WindowStyle = WindowStyle.ToolWindow
            };
            ThemeManager.ApplyTheme(window.Resources, WorkspaceTheme.Light);

            try
            {
                window.Show();
                window.UpdateLayout();

                var headers = FindVisualChildren<TabHeader>(strip).ToArray();
                Assert.Equal(3, headers.Length);
                foreach (var header in headers)
                {
                    header.RaiseEvent(new MouseEventArgs(Mouse.PrimaryDevice, 0)
                    {
                        RoutedEvent = Mouse.MouseLeaveEvent
                    });
                }
                PumpDispatcher();
                var separators = headers.Select(header =>
                    FindVisualChildren<Rectangle>(header).Single(rectangle => rectangle.Width == 1)).ToArray();

                Assert.False(headers[0].IsSeparatorVisible);
                Assert.True(headers[1].IsSeparatorVisible);
                Assert.False(headers[2].IsSeparatorVisible);
                Assert.Equal(Visibility.Visible, separators[1].Visibility);

                Assert.True(manager.Activate(second.Id));
                PumpDispatcher();
                window.UpdateLayout();
                Assert.False(headers[0].IsSeparatorVisible);
                Assert.False(headers[1].IsSeparatorVisible);

                Assert.True(manager.Activate(first.Id));
                PumpDispatcher();
                window.UpdateLayout();
                Assert.True(headers[1].IsSeparatorVisible);

                headers[2].RaiseEvent(new MouseEventArgs(Mouse.PrimaryDevice, 0)
                {
                    RoutedEvent = Mouse.MouseEnterEvent
                });
                Assert.False(headers[1].IsSeparatorVisible);

                headers[2].RaiseEvent(new MouseEventArgs(Mouse.PrimaryDevice, 0)
                {
                    RoutedEvent = Mouse.MouseLeaveEvent
                });
                Assert.True(headers[1].IsSeparatorVisible);
            }
            finally
            {
                window.Close();
            }
        });
    }

    [Fact]
    public void TabHeader_RendersPinGlyphAndKeepsUnsavedIndicatorBesideTitle()
    {
        RunOnStaThread(() =>
        {
            var manager = new TabManager();
            var tab = new WorkspaceTab("pinned-dirty", "Pinned and dirty", "demo.pinned",
                isPinned: true);
            tab.HasUnsavedChanges = true;
            manager.Add(tab);

            var header = new TabHeader { Tab = tab, Manager = manager };
            var window = new Window
            {
                Content = header,
                Width = 280,
                Height = 64,
                ShowInTaskbar = false,
                WindowStyle = WindowStyle.ToolWindow
            };
            ThemeManager.ApplyCustomTheme(window.Resources,
                new ResourceDictionary { ["Workspace.Accent"] = Brushes.Orange },
                WorkspaceTheme.Light);

            try
            {
                window.Show();
                window.UpdateLayout();

                var pin = FindVisualChildren<Path>(header).Single(path => AutomationProperties.GetName(path) == "Pinned tab");
                var unsaved = Assert.Single(FindVisualChildren<Ellipse>(header));

                Assert.Equal(Visibility.Visible, pin.Visibility);
                Assert.NotNull(pin.Data);
                Assert.NotEqual("●", pin.Data.ToString());
                Assert.Same(Brushes.Orange, pin.Fill);
                Assert.Equal(Visibility.Visible, unsaved.Visibility);
                Assert.Same(Brushes.Orange, unsaved.Fill);
                Assert.Equal("Unsaved changes", AutomationProperties.GetName(unsaved));
            }
            finally
            {
                window.Close();
            }
        });
    }

    [Fact]
    public void TabHeader_ClipsItsContentToRoundedTopCorners()
    {
        RunOnStaThread(() =>
        {
            var manager = new TabManager();
            var tab = CreateTab("rounded-clip");
            manager.Add(tab);
            var header = new TabHeader { Tab = tab, Manager = manager };
            var window = new Window
            {
                Content = header,
                Width = 260,
                Height = 64,
                ShowInTaskbar = false,
                WindowStyle = WindowStyle.ToolWindow
            };
            ThemeManager.ApplyTheme(window.Resources, WorkspaceTheme.Light);

            try
            {
                window.Show();
                window.UpdateLayout();

                var root = FindVisualChildren<Border>(header)
                    .Single(border => border.CornerRadius == new CornerRadius(8, 8, 0, 0));
                Assert.True(root.ClipToBounds);
                Assert.IsAssignableFrom<Geometry>(root.Clip);
            }
            finally
            {
                window.Close();
            }
        });
    }

    private static void PumpDispatcher() =>
        Dispatcher.CurrentDispatcher.Invoke(DispatcherPriority.ApplicationIdle, new Action(() => { }));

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
