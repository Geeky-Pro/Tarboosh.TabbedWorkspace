using System.Threading;
using System.Windows;
using Tarboosh.TabbedWorkspace;
using Tarboosh.TabbedWorkspace.Models;
using TabbedWorkspaceControl = Tarboosh.UI.Controls.TabbedWorkspace;
using Xunit;

namespace Tarboosh.TabbedWorkspace.IntegrationTests;

public sealed class TabbedWorkspaceControlTests
{
    [Fact]
    public void Control_UsesManagerAsSourceOfTruthAndSynchronizesSelection()
    {
        RunOnStaThread(() =>
        {
            var manager = new TabManager();
            var firstState = new object();
            var first = new WorkspaceTab("first", "First", "screen.first", firstState);
            var second = new WorkspaceTab("second", "Second", "screen.second");
            manager.Add(first);
            manager.Add(second, activate: false);

            var workspace = new TabbedWorkspaceControl { Manager = manager };

            Assert.Same(first, workspace.SelectedItem);
            Assert.Equal(0, workspace.SelectedIndex);

            workspace.SelectedIndex = 1;

            Assert.Same(second, manager.ActiveTab);
            Assert.Same(second, workspace.SelectedItem);
            Assert.Equal(1, workspace.SelectedIndex);

            manager.Activate(first.Id);

            Assert.Same(first, workspace.SelectedItem);
            Assert.Equal(0, workspace.SelectedIndex);
            Assert.Same(firstState, workspace.SelectedContent);

            Assert.True(manager.Move(first.Id, 1));
            Assert.Equal(1, workspace.SelectedIndex);
        });
    }

    [Fact]
    public void Control_SelectionCanBeChangedBySelectedItem()
    {
        RunOnStaThread(() =>
        {
            var manager = new TabManager();
            var first = new WorkspaceTab("first", "First", "screen.first");
            var second = new WorkspaceTab("second", "Second", "screen.second");
            manager.Add(first);
            manager.Add(second, activate: false);

            var workspace = new TabbedWorkspaceControl { Manager = manager };
            workspace.SelectedItem = second;

            Assert.Same(second, manager.ActiveTab);
            Assert.Equal(1, workspace.SelectedIndex);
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
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
    }
}
