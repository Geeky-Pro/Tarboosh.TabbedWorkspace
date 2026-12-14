using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Tarboosh.TabbedWorkspace;
using Tarboosh.TabbedWorkspace.Models;
using Tarboosh.UI.Controls;
using Xunit;

namespace Tarboosh.TabbedWorkspace.IntegrationTests;

public sealed class TabbedWorkspaceCommandTests
{
    [Fact]
    public void PublicControl_NewTabCommandIsForwardedAndExecutedWithManagerParameter()
    {
        RunOnStaThread(() =>
        {
            var control = new Tarboosh.UI.Controls.TabbedWorkspace();
            var manager = control.Manager;
            var command = new RecordingCommand();
            control.NewTabCommand = command;
            var strip = Assert.IsType<TabStrip>(control.FindName("PART_TabStrip"));
            var window = new Window { Content = control, Width = 900, Height = 600, ShowInTaskbar = false };

            try
            {
                window.Show();
                window.UpdateLayout();
                var button = Assert.IsType<Button>(strip.FindName("NewTabButton"));
                button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

                Assert.Equal(1, command.ExecutionCount);
                Assert.Same(manager, command.LastParameter);
            }
            finally
            {
                window.Close();
            }
        });
    }

    [Fact]
    public void NewTabButton_RaisesLegacyEventWhenNoCommandIsProvided()
    {
        RunOnStaThread(() =>
        {
            var strip = new TabStrip { Manager = new TabManager() };
            var requested = 0;
            strip.NewTabRequested += (_, _) => requested++;
            var window = new Window { Content = strip, Width = 900, Height = 400, ShowInTaskbar = false };

            try
            {
                window.Show();
                window.UpdateLayout();
                var button = Assert.IsType<Button>(strip.FindName("NewTabButton"));
                button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Assert.Equal(1, requested);
            }
            finally
            {
                window.Close();
            }
        });
    }

    [Fact]
    public void CloseAllTabsAsync_UsesExistingUnsavedChangeGuard()
    {
        RunOnStaThread(() =>
        {
            var manager = new TabManager();
            var clean = new WorkspaceTab("clean", "Clean", "screen.clean");
            var dirty = new WorkspaceTab("dirty", "Dirty", "screen.dirty") { HasUnsavedChanges = true };
            manager.Add(clean);
            manager.Add(dirty, activate: false);
            var control = new Tarboosh.UI.Controls.TabbedWorkspace { Manager = manager };
            control.ConfirmUnsavedChangesAsync = (_, _) => ValueTask.FromResult(false);

            var closed = control.CloseAllTabsAsync().AsTask().GetAwaiter().GetResult();

            Assert.False(closed);
            Assert.Equal(2, manager.Tabs.Count);
            Assert.Contains(clean, manager.Tabs);
            Assert.Contains(dirty, manager.Tabs);
        });
    }

    [Fact]
    public void CloseAllTabsAsync_LeavesPinnedNonClosableTabOpen()
    {
        RunOnStaThread(() =>
        {
            var manager = new TabManager();
            var pinned = new WorkspaceTab("home", "Home", "screen.home", isPinned: true, canClose: false);
            var regular = new WorkspaceTab("document", "Document", "screen.document");
            manager.Add(pinned);
            manager.Add(regular, activate: false);
            var control = new Tarboosh.UI.Controls.TabbedWorkspace { Manager = manager };

            var closed = control.CloseAllTabsAsync().AsTask().GetAwaiter().GetResult();

            Assert.True(closed);
            Assert.Same(pinned, Assert.Single(manager.Tabs));
            Assert.DoesNotContain(regular, manager.Tabs);
        });
    }

    private sealed class RecordingCommand : ICommand
    {
        public int ExecutionCount { get; private set; }
        public object? LastParameter { get; private set; }
        public event EventHandler? CanExecuteChanged { add { } remove { } }

        public bool CanExecute(object? parameter) => true;

        public void Execute(object? parameter)
        {
            ExecutionCount++;
            LastParameter = parameter;
        }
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
