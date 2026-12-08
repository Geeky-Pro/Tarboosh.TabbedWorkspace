using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Data;
using System.Windows.Threading;
using Tarboosh.TabbedWorkspace;
using Tarboosh.TabbedWorkspace.Models;
using Tarboosh.UI;
using Tarboosh.UI.Adapters;
using Xunit;

namespace Tarboosh.TabbedWorkspace.IntegrationTests;

public sealed class TabbedWindowTests
{
    [Fact]
    public void Window_CreatesWorkspaceAndFloatingHostsByDefault()
    {
        RunOnStaThread(() =>
        {
            var window = new TabbedWindow();
            var logicalWindow = Assert.Single(window.WorkspaceManager.Windows);

            Assert.Same(logicalWindow, window.WorkspaceWindow);
            Assert.Same(logicalWindow.TabManager, window.Workspace.Manager);
            Assert.Same(window, window.FloatingWindowManager.GetWindow(logicalWindow.Id));

            var tab = new WorkspaceTab("orders", "Orders", "orders");
            window.TabManager.Add(tab);

            var floatingWindow = Assert.IsType<TabbedWindow>(
                window.FloatingWindowManager.TearOffTab(logicalWindow.Id, tab.Id));
            var floatingLogicalWindow = Assert.Single(window.WorkspaceManager.Windows,
                item => item.Id != logicalWindow.Id);

            Assert.NotSame(window.Workspace, floatingWindow.Workspace);
            Assert.Same(window.WorkspaceManager, floatingWindow.WorkspaceManager);
            Assert.Same(tab, Assert.Single(floatingWindow.TabManager.Tabs));
            Assert.Same(floatingLogicalWindow.TabManager, floatingWindow.Workspace.Manager);

            floatingWindow.Close();

            Assert.Same(tab, Assert.Single(window.TabManager.Tabs));
            Assert.Single(window.WorkspaceManager.Windows);

            window.Close();
            Assert.Empty(window.WorkspaceManager.Windows);
        });
    }

    [Fact]
    public void Window_InjectsWorkspaceManagerAndForwardsConsumerBindings()
    {
        RunOnStaThread(() =>
        {
            var workspaceManager = new WorkspaceManager();
            var item = new ConsumerItem("invoice-1", "Invoice 1");
            var items = new ObservableCollection<ConsumerItem> { item };
            var adapter = new DelegateWorkspaceTabItemAdapter<ConsumerItem>(
                value => new WorkspaceTab(value.Id, value.Title, "invoice", state: value),
                tab => (ConsumerItem)tab.State!);
            var viewModel = new SelectionViewModel { SelectedItem = item };
            var applicationHeader = new System.Windows.Controls.Border();
            var applicationToolbar = new System.Windows.Controls.Border();
            var window = new TabbedWindow
            {
                DataContext = viewModel,
                WorkspaceManager = workspaceManager,
                ItemAdapter = adapter,
                ItemsSource = items,
                ApplicationHeader = applicationHeader,
                ApplicationToolbar = applicationToolbar
            };
            window.SetBinding(TabbedWindow.SelectedItemProperty,
                new Binding(nameof(SelectionViewModel.SelectedItem)) { Mode = BindingMode.TwoWay });

            window.Show();
            window.UpdateLayout();
            Dispatcher.CurrentDispatcher.Invoke(DispatcherPriority.ApplicationIdle, new Action(() => { }));

            Assert.Same(workspaceManager, window.WorkspaceManager);
            Assert.Same(Assert.Single(workspaceManager.Windows), window.WorkspaceWindow);
            Assert.Same(items, window.Workspace.ItemsSource);
            Assert.Same(adapter, window.Workspace.ItemAdapter);
            Assert.Same(applicationHeader, window.Workspace.ApplicationHeader);
            Assert.Same(applicationToolbar, window.Workspace.ApplicationToolbar);
            var tab = Assert.Single(window.TabManager.Tabs);
            Assert.Same(item, window.Workspace.SelectedItem);
            Assert.Same(item, window.SelectedItem);
            Assert.Same(tab, window.SelectedTab);

            window.SelectedIndex = -1;

            Assert.Null(window.TabManager.ActiveTab);
            Assert.Single(window.TabManager.Tabs);
            Assert.Null(window.SelectedItem);
            Assert.Null(window.SelectedTab);
            Assert.Null(viewModel.SelectedItem);

            window.SelectedIndex = 0;
            Assert.Same(item, viewModel.SelectedItem);

            window.Close();
            PumpDispatcher();
            Assert.Empty(workspaceManager.Windows);
        });
    }

    [Fact]
    public void ChromelessWindow_CaptionDoubleClickTogglesNormalMaximizedAndMinimized()
    {
        RunOnStaThread(() =>
        {
            var window = new ChromelessWindow
            {
                WindowState = WindowState.Normal
            };

            window.ToggleCaptionWindowState();
            Assert.Equal(WindowState.Maximized, window.WindowState);

            window.ToggleCaptionWindowState();
            Assert.Equal(WindowState.Minimized, window.WindowState);
        });
    }

    [Fact]
    public void Window_CloseCancellationPreservesTabsAndFloatingHosts()
    {
        RunOnStaThread(() =>
        {
            var workspaceManager = new WorkspaceManager();
            var window = new TabbedWindow(workspaceManager);
            var tab = new WorkspaceTab("unsaved", "Unsaved", "document")
            {
                HasUnsavedChanges = true
            };
            window.TabManager.Add(tab);
            window.ConfirmUnsavedChangesAsync = (_, _) => ValueTask.FromResult(false);
            var floatingWindow = window.FloatingWindowManager.TearOffTab(
                window.WorkspaceWindow.Id, tab.Id);
            var floatingLogicalWindow = workspaceManager.Windows.Single(
                item => item.Id != window.WorkspaceWindow.Id);
            var wasClosed = false;
            window.Closed += (_, _) => wasClosed = true;

            window.Close();
            PumpDispatcher();

            Assert.False(wasClosed);
            Assert.Equal(2, workspaceManager.Windows.Count);
            Assert.Same(tab, Assert.Single(floatingLogicalWindow.TabManager.Tabs));
            Assert.True(floatingWindow.IsVisible);
            Assert.Same(floatingWindow,
                window.FloatingWindowManager.GetWindow(floatingLogicalWindow.Id));

            window.ConfirmUnsavedChangesAsync = (_, _) => ValueTask.FromResult(true);
            window.Close();
            PumpDispatcher();

            Assert.True(wasClosed);
            Assert.Empty(workspaceManager.Windows);
            Assert.False(floatingWindow.IsVisible);
        });
    }

    private sealed record ConsumerItem(string Id, string Title);

    private sealed class SelectionViewModel
    {
        public object? SelectedItem { get; set; }
    }

    private static void PumpDispatcher() =>
        Dispatcher.CurrentDispatcher.Invoke(DispatcherPriority.ApplicationIdle, new Action(() => { }));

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
