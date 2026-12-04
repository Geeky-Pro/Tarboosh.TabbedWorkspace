using System;
using System.Threading;
using System.Windows;
using Tarboosh.TabbedWorkspace;
using Tarboosh.UI;
using Xunit;

namespace Tarboosh.TabbedWorkspace.IntegrationTests;

public sealed class WorkspaceWindowPlacementTrackerTests
{
    [Fact]
    public void ApplySavedPlacement_UsesPrimaryWorkAreaWhenSavedBoundsAreOffscreen()
    {
        RunOnStaThread(() =>
        {
            var workspaceWindow = new WorkspaceManager().CreateWindow("main");
            var window = new Window { Width = 900, Height = 700, ShowInTaskbar = false };
            var offscreen = new WorkspaceWindowPlacement(
                SystemParameters.VirtualScreenLeft + SystemParameters.VirtualScreenWidth + 500,
                SystemParameters.VirtualScreenTop + SystemParameters.VirtualScreenHeight + 500,
                900,
                700);

            WorkspaceWindowPlacementTracker.ApplySavedPlacement(window, offscreen);

            Assert.Equal(WindowStartupLocation.Manual, window.WindowStartupLocation);
            Assert.True(window.Left >= SystemParameters.WorkArea.Left);
            Assert.True(window.Top >= SystemParameters.WorkArea.Top);
            Assert.True(window.Left + window.Width <= SystemParameters.WorkArea.Right + 1);
            Assert.True(window.Top + window.Height <= SystemParameters.WorkArea.Bottom + 1);
            Assert.Null(workspaceWindow.Placement);
        });
    }

    [Fact]
    public void Tracker_CapturesNormalWindowBoundsIntoLogicalWorkspaceMetadata()
    {
        RunOnStaThread(() =>
        {
            var workspaceWindow = new WorkspaceManager().CreateWindow("main");
            var window = new Window
            {
                Width = 420,
                Height = 320,
                Left = 30,
                Top = 40,
                ShowInTaskbar = false,
                WindowStartupLocation = WindowStartupLocation.Manual
            };

            using var tracker = new WorkspaceWindowPlacementTracker(window, workspaceWindow);
            try
            {
                window.Show();
                window.Left = 130;
                window.Top = 140;
                window.Width = 640;
                window.Height = 480;
                window.UpdateLayout();

                Assert.NotNull(workspaceWindow.Placement);
                Assert.Equal(130, workspaceWindow.Placement!.Left, 0);
                Assert.Equal(140, workspaceWindow.Placement.Top, 0);
                Assert.Equal(640, workspaceWindow.Placement.Width, 0);
                Assert.Equal(480, workspaceWindow.Placement.Height, 0);
                Assert.False(workspaceWindow.Placement.IsMaximized);
            }
            finally
            {
                window.Close();
            }
        });
    }

    private static void RunOnStaThread(Action action)
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try { action(); }
            catch (Exception exception) { failure = exception; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        if (failure is not null)
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
    }
}
