using System;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using Tarboosh.TabbedWorkspace;
using Tarboosh.TabbedWorkspace.Events;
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
    public void TearOffTab_InheritsRtlDirectionAndRenderedSourceSize()
    {
        RunOnStaThread(() =>
        {
            var workspace = new WorkspaceManager();
            var primary = workspace.CreateWindow("main");
            var tab = new WorkspaceTab("rtl-document", "RTL Document", "document");
            primary.TabManager.Add(tab);
            var primaryHost = new Window
            {
                Width = 960,
                Height = 680,
                FlowDirection = FlowDirection.RightToLeft
            };
            primaryHost.Show();
            primaryHost.UpdateLayout();

            var manager = new FloatingWindowManager(workspace, _ => new Window());
            manager.RegisterPrimaryWindow(primary.Id, primaryHost);

            var floatingHost = manager.TearOffTab(primary.Id, tab.Id);
            floatingHost.UpdateLayout();
            Assert.Equal(FlowDirection.RightToLeft, floatingHost.FlowDirection);
            Assert.InRange(Math.Abs(floatingHost.ActualWidth - primaryHost.ActualWidth), 0, 2);
            Assert.InRange(Math.Abs(floatingHost.ActualHeight - primaryHost.ActualHeight), 0, 2);

            floatingHost.Close();
            primaryHost.Close();
        });
    }

    [Fact]
    public void TearOffTab_DoesNotInheritUnmeasuredSourceDimensions()
    {
        RunOnStaThread(() =>
        {
            var workspace = new WorkspaceManager();
            var primary = workspace.CreateWindow("main");
            var tab = new WorkspaceTab("unmeasured-document", "Unmeasured Document", "document");
            primary.TabManager.Add(tab);
            var primaryHost = new Window
            {
                FlowDirection = FlowDirection.RightToLeft
            };

            Assert.Equal(0, primaryHost.ActualWidth);
            Assert.Equal(0, primaryHost.ActualHeight);

            var manager = new FloatingWindowManager(workspace, _ => new Window
            {
                Width = 480
            });
            manager.RegisterPrimaryWindow(primary.Id, primaryHost);

            var floatingHost = manager.TearOffTab(primary.Id, tab.Id);

            // The explicit factory width remains intact, and the unmeasured source height
            // is not converted into a synthetic 1-DIP value. WPF may resolve an automatic
            // Height during Show(), so assert the observable regression rather than NaN.
            Assert.Equal(480, floatingHost.Width);
            Assert.NotEqual(1d, floatingHost.Height);
            Assert.NotEqual(1d, floatingHost.ActualHeight);
            Assert.Equal(FlowDirection.RightToLeft, floatingHost.FlowDirection);

            floatingHost.Close();
        });
    }

    [Fact]
    public void TearOffTab_InheritsLeftToRightDirection()
    {
        RunOnStaThread(() =>
        {
            var workspace = new WorkspaceManager();
            var primary = workspace.CreateWindow("main");
            var tab = new WorkspaceTab("ltr-document", "LTR Document", "document");
            primary.TabManager.Add(tab);
            var primaryHost = new Window
            {
                Width = 900,
                Height = 620,
                FlowDirection = FlowDirection.LeftToRight
            };
            primaryHost.Show();
            primaryHost.UpdateLayout();

            var manager = new FloatingWindowManager(workspace, _ => new Window());
            manager.RegisterPrimaryWindow(primary.Id, primaryHost);

            var floatingHost = manager.TearOffTab(primary.Id, tab.Id);

            Assert.Equal(FlowDirection.LeftToRight, floatingHost.FlowDirection);
            floatingHost.Close();
            primaryHost.Close();
        });
    }

    [Fact]
    public void TearOffTab_DoesNotOverrideFactoryConfiguredWidthOrHeight()
    {
        RunOnStaThread(() =>
        {
            var workspace = new WorkspaceManager();
            var primary = workspace.CreateWindow("main");
            var tab = new WorkspaceTab("sized-document", "Sized Document", "document");
            primary.TabManager.Add(tab);
            var primaryHost = new Window
            {
                Width = 1000,
                Height = 720,
                FlowDirection = FlowDirection.RightToLeft
            };
            primaryHost.Show();
            primaryHost.UpdateLayout();

            var manager = new FloatingWindowManager(workspace, _ => new Window
            {
                Width = 480,
                Height = 320
            });
            manager.RegisterPrimaryWindow(primary.Id, primaryHost);

            var floatingHost = manager.TearOffTab(primary.Id, tab.Id);

            Assert.Equal(480, floatingHost.Width);
            Assert.Equal(320, floatingHost.Height);
            Assert.Equal(FlowDirection.RightToLeft, floatingHost.FlowDirection);
            floatingHost.Close();
            primaryHost.Close();
        });
    }

    [Fact]
    public void ReattachTab_PreservesPrimaryRtlDirection()
    {
        RunOnStaThread(() =>
        {
            var workspace = new WorkspaceManager();
            var primary = workspace.CreateWindow("main");
            var tab = new WorkspaceTab("rtl-reattach", "RTL Reattach", "document");
            primary.TabManager.Add(tab);
            var primaryHost = new Window
            {
                Width = 900,
                Height = 620,
                FlowDirection = FlowDirection.RightToLeft
            };
            primaryHost.Show();
            primaryHost.UpdateLayout();

            var manager = new FloatingWindowManager(workspace, _ => new Window());
            manager.RegisterPrimaryWindow(primary.Id, primaryHost);
            var floatingHost = manager.TearOffTab(primary.Id, tab.Id);

            Assert.Equal(FlowDirection.RightToLeft, floatingHost.FlowDirection);
            var floatingWorkspace = Assert.Single(workspace.Windows, item => item.Id != primary.Id);
            Assert.True(manager.ReattachTab(floatingWorkspace.Id, tab.Id));

            Assert.Equal(FlowDirection.RightToLeft, primaryHost.FlowDirection);
            Assert.Same(tab, Assert.Single(primary.TabManager.Tabs));
            Assert.False(floatingHost.IsVisible);
            primaryHost.Close();
        });
    }

    [Fact]
    public void RegisterPrimaryWindow_RejectsAnotherCoordinatorForTheSameWorkspace()
    {
        RunOnStaThread(() =>
        {
            var workspace = new WorkspaceManager();
            var firstPrimary = workspace.CreateWindow("primary-one");
            var secondPrimary = workspace.CreateWindow("primary-two");
            var firstManager = new FloatingWindowManager(workspace, _ => new Window());
            var secondManager = new FloatingWindowManager(workspace, _ => new Window());

            firstManager.RegisterPrimaryWindow(firstPrimary.Id, new Window());

            var exception = Assert.Throws<InvalidOperationException>(() =>
                secondManager.RegisterPrimaryWindow(secondPrimary.Id, new Window()));

            Assert.Contains("exactly one primary", exception.Message.ToLowerInvariant());
            Assert.Equal(firstPrimary.Id, firstManager.PrimaryWindowId);
            Assert.Null(secondManager.PrimaryWindowId);
            firstManager.Shutdown();
        });
    }

    [Fact]
    public void Shutdown_WhenTransferObserverThrowsCanBeRetriedWithoutReleasingPrimaryOwnership()
    {
        RunOnStaThread(() =>
        {
            var workspace = new WorkspaceManager();
            var primary = workspace.CreateWindow("main");
            var tab = new WorkspaceTab("shutdown-retry", "Shutdown Retry", "document");
            primary.TabManager.Add(tab);
            var manager = new FloatingWindowManager(workspace, _ => new Window());
            manager.RegisterPrimaryWindow(primary.Id, new Window());
            var floatingHost = manager.TearOffTab(primary.Id, tab.Id);
            EventHandler<TabTransferredEventArgs> throwingObserver = (_, _) =>
                throw new InvalidOperationException("Observer failure.");
            workspace.TabTransferred += throwingObserver;

            Assert.Throws<InvalidOperationException>(() => manager.Shutdown());

            Assert.Same(tab, Assert.Single(primary.TabManager.Tabs));
            Assert.True(floatingHost.IsVisible);
            var competingManager = new FloatingWindowManager(workspace, _ => new Window());
            Assert.Throws<InvalidOperationException>(() =>
                competingManager.RegisterPrimaryWindow(primary.Id, new Window()));

            workspace.TabTransferred -= throwingObserver;
            manager.Shutdown();

            Assert.False(floatingHost.IsVisible);
            var replacementManager = new FloatingWindowManager(workspace, _ => new Window());
            replacementManager.RegisterPrimaryWindow(primary.Id, new Window());
            replacementManager.Shutdown();
        });
    }

    [Fact]
    public void TearOffTab_UsesProvidedScreenPositionInDeviceIndependentUnits()
    {
        RunOnStaThread(() =>
        {
            var workspace = new WorkspaceManager();
            var primary = workspace.CreateWindow("main");
            var tab = new WorkspaceTab("positioned", "Positioned", "positioned");
            primary.TabManager.Add(tab);
            var manager = new FloatingWindowManager(workspace, _ => new Window());
            manager.RegisterPrimaryWindow(primary.Id, new Window());
            var requestedPosition = new Point(640.5, 320.25);

            var floatingHost = manager.TearOffTab(primary.Id, tab.Id, requestedPosition);

            // WPF may round fractional window coordinates to whole device-independent pixels.
            Assert.InRange(Math.Abs(floatingHost.Left - requestedPosition.X), 0, 0.5);
            Assert.InRange(Math.Abs(floatingHost.Top - requestedPosition.Y), 0, 0.5);
            floatingHost.Close();
        });
    }

    [Fact]
    public void ReattachTab_LastTabMovesToPrimaryAndClosesFloatingHost()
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
            Assert.DoesNotContain(workspace.Windows, item => item.Id == floatingWorkspace.Id);
            Assert.False(floatingHost.IsVisible);
            Assert.Null(manager.GetWindow(floatingWorkspace.Id));
            Assert.Single(workspace.Windows);
        });
    }


    [Fact]
    public void ClosingLastTabAutomaticallyClosesFloatingHost()
    {
        RunOnStaThread(() =>
        {
            var workspace = new WorkspaceManager();
            var primary = workspace.CreateWindow("main");
            var tab = new WorkspaceTab("reports", "Reports", "reports");
            primary.TabManager.Add(tab);
            var manager = new FloatingWindowManager(workspace, _ => new Window());
            manager.RegisterPrimaryWindow(primary.Id, new Window());

            var floatingHost = manager.TearOffTab(primary.Id, tab.Id);
            var floatingWorkspace = Assert.Single(workspace.Windows, item => item.Id != primary.Id);

            Assert.True(floatingWorkspace.TabManager.Remove(tab.Id));

            Assert.False(floatingHost.IsVisible);
            Assert.Null(manager.GetWindow(floatingWorkspace.Id));
            Assert.Single(workspace.Windows);
            Assert.Empty(primary.TabManager.Tabs);
        });
    }

    [Fact]
    public void ReattachingOneOfMultipleTabsKeepsHostOpenUntilLastTabMoves()
    {
        RunOnStaThread(() =>
        {
            var workspace = new WorkspaceManager();
            var primary = workspace.CreateWindow("main");
            var first = new WorkspaceTab("first", "First", "first");
            var second = new WorkspaceTab("second", "Second", "second");
            primary.TabManager.Add(first);
            primary.TabManager.Add(second, activate: false);
            var manager = new FloatingWindowManager(workspace, _ => new Window());
            manager.RegisterPrimaryWindow(primary.Id, new Window());

            var floatingHost = manager.TearOffTab(primary.Id, first.Id);
            var floatingWorkspace = Assert.Single(workspace.Windows, item => item.Id != primary.Id);
            Assert.True(workspace.TransferTab(primary.Id, floatingWorkspace.Id, second.Id));

            Assert.True(manager.ReattachTab(floatingWorkspace.Id, first.Id));
            Assert.True(floatingHost.IsVisible);
            Assert.Same(second, Assert.Single(floatingWorkspace.TabManager.Tabs));

            Assert.True(manager.ReattachTab(floatingWorkspace.Id, second.Id));
            Assert.False(floatingHost.IsVisible);
            Assert.Null(manager.GetWindow(floatingWorkspace.Id));
            Assert.Single(workspace.Windows);
            Assert.Equal(2, primary.TabManager.Tabs.Count);
        });
    }

    [Fact]
    public void DragHold_KeepsAnEmptyFloatingSourceAliveUntilTabIsRestored()
    {
        RunOnStaThread(() =>
        {
            var workspace = new WorkspaceManager();
            var primary = workspace.CreateWindow("main");
            var tab = new WorkspaceTab("dragged", "Dragged", "dragged");
            primary.TabManager.Add(tab);
            var manager = new FloatingWindowManager(workspace, _ => new Window());
            manager.RegisterPrimaryWindow(primary.Id, new Window());

            var sourceHost = manager.TearOffTab(primary.Id, tab.Id);
            var sourceWindow = workspace.Windows.Single(item => item.Id != primary.Id);

            using (manager.AcquireDragHold(sourceWindow.Id))
            {
                var dragHost = manager.TearOffTab(sourceWindow.Id, tab.Id, ownedBySource: false);
                var dragWindow = workspace.Windows.Single(item =>
                    item.Id != primary.Id && item.Id != sourceWindow.Id);

                Assert.True(sourceHost.IsVisible);
                Assert.Contains(workspace.Windows, item => item.Id == sourceWindow.Id);
                Assert.True(workspace.TransferTab(dragWindow.Id, sourceWindow.Id, tab.Id));

                Assert.False(dragHost.IsVisible);
                Assert.True(sourceHost.IsVisible);
                Assert.Same(tab, Assert.Single(sourceWindow.TabManager.Tabs));
            }

            Assert.True(sourceHost.IsVisible);
            sourceHost.Close();
            Assert.Same(tab, Assert.Single(primary.TabManager.Tabs));
        });
    }

    [Fact]
    public void DragHold_ClosesAnEmptyFloatingSourceWhenTheLeaseIsReleased()
    {
        RunOnStaThread(() =>
        {
            var workspace = new WorkspaceManager();
            var primary = workspace.CreateWindow("main");
            var tab = new WorkspaceTab("dragged", "Dragged", "dragged");
            primary.TabManager.Add(tab);
            var manager = new FloatingWindowManager(workspace, _ => new Window());
            manager.RegisterPrimaryWindow(primary.Id, new Window());

            var sourceHost = manager.TearOffTab(primary.Id, tab.Id);
            var sourceWindow = workspace.Windows.Single(item => item.Id != primary.Id);
            var hold = manager.AcquireDragHold(sourceWindow.Id);
            var dragHost = manager.TearOffTab(sourceWindow.Id, tab.Id, ownedBySource: false);

            Assert.True(sourceHost.IsVisible);
            Assert.Empty(sourceWindow.TabManager.Tabs);

            hold.Dispose();

            Assert.False(sourceHost.IsVisible);
            Assert.DoesNotContain(workspace.Windows, item => item.Id == sourceWindow.Id);
            Assert.True(dragHost.IsVisible);

            dragHost.Close();
            Assert.Same(tab, Assert.Single(primary.TabManager.Tabs));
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

    [Fact]
    public void ShouldMoveFloatingHostWithSingleTab_OnlyForSingleTabFloatingWindows()
    {
        RunOnStaThread(() =>
        {
            var workspace = new WorkspaceManager();
            var primary = workspace.CreateWindow("main");
            primary.TabManager.Add(new WorkspaceTab("primary-tab", "Primary", "primary"));
            var manager = new FloatingWindowManager(workspace, _ => new Window());
            manager.RegisterPrimaryWindow(primary.Id, new Window());

            var floatingTab = new WorkspaceTab("floating-tab", "Floating", "floating");
            primary.TabManager.Add(floatingTab);
            var floatingHost = manager.TearOffTab(primary.Id, floatingTab.Id);
            var floatingWindow = workspace.Windows.Single(item => item.Id != primary.Id);

            Assert.True(manager.ShouldMoveFloatingHostWithSingleTab(floatingWindow.Id));
            Assert.False(manager.ShouldMoveFloatingHostWithSingleTab(primary.Id));

            var secondTab = new WorkspaceTab("second-floating-tab", "Second", "second");
            floatingWindow.TabManager.Add(secondTab);
            Assert.False(manager.ShouldMoveFloatingHostWithSingleTab(floatingWindow.Id));

            Assert.True(floatingWindow.TabManager.Remove(secondTab.Id));
            Assert.True(manager.ShouldMoveFloatingHostWithSingleTab(floatingWindow.Id));

            floatingHost.Close();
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
