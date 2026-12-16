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
            PumpDispatcher();

            // Chrome-like: closing the floating window closes its tabs.
            Assert.Empty(window.TabManager.Tabs);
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
    public void ChromelessWindow_CaptionDoubleClickTogglesNormalAndMaximized()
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
            Assert.Equal(WindowState.Normal, window.WindowState);
        });
    }

    [Fact]
    public void Window_CloseWithCleanNonClosablePinnedTabClosesWorkspace()
    {
        RunOnStaThread(() =>
        {
            var workspaceManager = new WorkspaceManager();
            var window = new TabbedWindow(workspaceManager);
            var pinned = new WorkspaceTab("home", "Home", "screen.home", isPinned: true, canClose: false);
            window.TabManager.Add(pinned);
            var wasClosed = false;
            window.Closed += (_, _) => wasClosed = true;

            window.Close();
            PumpDispatcher();

            Assert.True(wasClosed);
            Assert.Empty(workspaceManager.Windows);
            Assert.Empty(window.TabManager.Tabs);
        });
    }

    [Fact]
    public void Window_CloseWithDirtyNonClosablePinnedTabStillRequiresConfirmation()
    {
        RunOnStaThread(() =>
        {
            var workspaceManager = new WorkspaceManager();
            var window = new TabbedWindow(workspaceManager);
            var pinned = new WorkspaceTab("home", "Home", "screen.home", isPinned: true, canClose: false)
            {
                HasUnsavedChanges = true
            };
            window.TabManager.Add(pinned);
            window.ConfirmUnsavedChangesAsync = (_, _) => ValueTask.FromResult(false);
            var wasClosed = false;
            var trace = new System.Collections.Generic.List<string>();
            window.Closing += (_, _) => trace.Add("primary-closing");
            window.Closed += (_, _) => { wasClosed = true; trace.Add("primary-closed"); };
            floatingWindow.Closing += (_, _) => trace.Add("floating-closing");
            floatingWindow.Closed += (_, _) => trace.Add("floating-closed");
            window.Show();

            window.Close();
            PumpDispatcher();

            Assert.False(wasClosed, string.Join(">", trace));
            Assert.Same(pinned, Assert.Single(window.TabManager.Tabs));
            Assert.True(pinned.HasUnsavedChanges);

            window.ConfirmUnsavedChangesAsync = (_, _) => ValueTask.FromResult(true);
            window.Close();
            PumpDispatcher();

            Assert.True(wasClosed);
            Assert.Empty(workspaceManager.Windows);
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
            var guardCalls = 0;
            window.ConfirmUnsavedChangesAsync = (_, _) =>
            {
                guardCalls++;
                return ValueTask.FromResult(false);
            };
            var floatingWindow = window.FloatingWindowManager.TearOffTab(
                window.WorkspaceWindow.Id, tab.Id);
            var floatingLogicalWindow = workspaceManager.Windows.Single(
                item => item.Id != window.WorkspaceWindow.Id);
            var wasClosed = false;
            var trace = new System.Collections.Generic.List<string>();
            window.Closing += (_, _) => trace.Add("primary-closing");
            window.Closed += (_, _) => { wasClosed = true; trace.Add("primary-closed"); };
            floatingWindow.Closing += (_, _) => trace.Add("floating-closing");
            floatingWindow.Closed += (_, _) => trace.Add("floating-closed");
            window.Show();

            window.Close();
            PumpDispatcher();

            Assert.True(tab.HasUnsavedChanges);
            Assert.Equal(1, guardCalls);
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

    [Fact]
    public void FloatingHost_EmptyAfterDeferralReleaseReconcilesItsWindow()
    {
        RunOnStaThread(() =>
        {
            var workspaceManager = new WorkspaceManager();
            var window = new TabbedWindow(workspaceManager);
            window.Show();
            window.UpdateLayout();

            var tab = new WorkspaceTab("removed-during-close", "Removed", "document");
            window.TabManager.Add(tab);

            var floatingWindow = Assert.IsType<TabbedWindow>(
                window.FloatingWindowManager.TearOffTab(window.WorkspaceWindow.Id, tab.Id));
            floatingWindow.Show();

            using (window.FloatingWindowManager.DeferEmptyFloatingWindowClosure())
            {
                var floatingLogicalWindow = Assert.Single(workspaceManager.Windows,
                    item => item.Id != window.WorkspaceWindow.Id);
                Assert.True(floatingLogicalWindow.TabManager.Remove(tab.Id));
                Assert.True(floatingWindow.IsVisible);
            }

            PumpDispatcher();

            Assert.False(floatingWindow.IsVisible);
            Assert.True(window.IsVisible);
        });
    }

    [Fact]
    public void InjectedManager_RejectsSecondPrimaryWithoutLeavingAnOrphanWorkspaceWindow()
    {
        RunOnStaThread(() =>
        {
            var workspaceManager = new WorkspaceManager();
            var first = new TabbedWindow(workspaceManager);

            var exception = Assert.Throws<InvalidOperationException>(() =>
                new TabbedWindow(workspaceManager));

            Assert.Contains("exactly one primary", exception.Message.ToLowerInvariant());
            Assert.Same(first.WorkspaceWindow, Assert.Single(workspaceManager.Windows));

            first.Close();
            PumpDispatcher();
            Assert.Empty(workspaceManager.Windows);
        });
    }

    [Fact]
    public void WorkspaceManagerProperty_RejectsManagerAlreadyOwnedByAnotherPrimary()
    {
        RunOnStaThread(() =>
        {
            var firstManager = new WorkspaceManager();
            var secondManager = new WorkspaceManager();
            var first = new TabbedWindow(firstManager);
            var second = new TabbedWindow(secondManager);

            var exception = Assert.Throws<InvalidOperationException>(() =>
                second.WorkspaceManager = firstManager);

            Assert.Contains("exactly one primary", exception.Message.ToLowerInvariant());
            Assert.Same(secondManager, second.WorkspaceManager);
            Assert.Single(firstManager.Windows);
            Assert.Single(secondManager.Windows);

            first.Close();
            second.Close();
            PumpDispatcher();
            Assert.Empty(firstManager.Windows);
            Assert.Empty(secondManager.Windows);
        });
    }

    [Fact]
    public void InjectedManager_CanBeReusedAfterItsPrimaryCloses()
    {
        RunOnStaThread(() =>
        {
            var workspaceManager = new WorkspaceManager();
            var first = new TabbedWindow(workspaceManager);
            first.Close();
            PumpDispatcher();

            Assert.Empty(workspaceManager.Windows);

            var second = new TabbedWindow(workspaceManager);
            Assert.Same(second, second.FloatingWindowManager.GetWindow(second.WorkspaceWindow.Id));
            Assert.Single(workspaceManager.Windows);

            second.Close();
            PumpDispatcher();
            Assert.Empty(workspaceManager.Windows);
        });
    }

    [Fact]
    public void FloatingHost_CancellationAndConcurrentRemovalDeferralClosesOnlyEmptyHost()
    {
        RunOnStaThread(() =>
        {
            var workspaceManager = new WorkspaceManager();
            var window = new TabbedWindow(workspaceManager);
            window.Show();

            var tab = new WorkspaceTab("concurrent-remove", "Concurrent", "document")
            {
                HasUnsavedChanges = true
            };
            window.TabManager.Add(tab);

            var floatingWindow = Assert.IsType<TabbedWindow>(
                window.FloatingWindowManager.TearOffTab(window.WorkspaceWindow.Id, tab.Id));
            floatingWindow.Show();

            var guardStarted = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var guardResult = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            window.ConfirmUnsavedChangesAsync = async (_, _) =>
            {
                guardStarted.TrySetResult(true);
                return await guardResult.Task;
            };

            var wasClosed = false;
            window.Closed += (_, _) => wasClosed = true;

            window.Close();
            Assert.True(guardStarted.Task.Wait(TimeSpan.FromSeconds(5)));

            var floatingLogicalWindow = Assert.Single(workspaceManager.Windows,
                item => item.Id != window.WorkspaceWindow.Id);
            tab.HasUnsavedChanges = false;
            var removed = floatingLogicalWindow.TabManager.Remove(tab.Id);
            Assert.True(removed, $"Concurrent removal failed. Floating tabs: {string.Join(',', floatingLogicalWindow.TabManager.Tabs.Select(item => item.Id))}; target: {tab.Id}");
            guardResult.TrySetResult(false);
            PumpDispatcher();

            Assert.False(wasClosed, $"Primary window closed concurrently; visible={window.IsVisible}");
            Assert.False(floatingWindow.IsVisible);
            Assert.Empty(workspaceManager.Windows.SelectMany(item => item.TabManager.Tabs));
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
