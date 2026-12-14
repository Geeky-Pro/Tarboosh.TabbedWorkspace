using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Threading;
using System.Threading.Tasks;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Tarboosh.TabbedWorkspace;
using Tarboosh.TabbedWorkspace.Models;
using Tarboosh.UI;
using Tarboosh.UI.Content;
using Tarboosh.UI.Controls;
using TabbedWorkspaceControl = Tarboosh.UI.Controls.TabbedWorkspace;
using Xunit;

namespace Tarboosh.TabbedWorkspace.IntegrationTests;

public sealed class ScreenRestorePipelineTests
{
    [Fact]
    public void OpenScreenAsync_UsesAtomicWorkspaceOpen_AndKeepsContentFailuresOutOfFailedResult()
    {
        RunOnStaThread(() =>
        {
            var workspace = new WorkspaceManager { DuplicatePolicy = DuplicateTabPolicy.ActivateExisting };
            var window = workspace.CreateWindow("primary");
            var catalog = new ScreenCatalog();
            var stateFactoryCalls = 0;
            var viewFactoryCalls = 0;
            catalog.RegisterScreen<InvoiceParameters, UserControl>("invoice", screen =>
            {
                screen.TitleSelector = parameters => $"Invoice #{parameters.Id}";
                screen.TabKeySelector = parameters => $"invoice:{parameters.Id}";
                screen.StateFactory = parameters =>
                {
                    stateFactoryCalls++;
                    return new InvoiceState(parameters.Id);
                };
                screen.ViewFactory = context =>
                {
                    Assert.Equal(279, context.Parameters.Id);
                    Assert.IsType<InvoiceState>(context.State);
                    viewFactoryCalls++;
                    return new UserControl();
                };
            });

            var control = CreateHost(workspace, window, catalog);
            var first = control.OpenScreenAsync("invoice", new InvoiceParameters(279)).GetAwaiter().GetResult();
            var second = control.OpenScreenAsync("invoice", new InvoiceParameters(279)).GetAwaiter().GetResult();

            Assert.Equal(ScreenOpenStatus.Opened, first.Status);
            Assert.Equal(ScreenOpenStatus.ActivatedExisting, second.Status);
            Assert.Same(first.Tab, second.Tab);
            Assert.Equal("invoice:279", first.Tab!.TabKey);
            Assert.Equal(1, stateFactoryCalls);
            Assert.Equal(1, viewFactoryCalls);

            var offDispatcherOpen = Task.Run(() => control.OpenScreenAsync("invoice", new InvoiceParameters(280)).AsTask());
            PumpUntil(offDispatcherOpen);
            Assert.Equal(ScreenOpenStatus.Opened, offDispatcherOpen.Result.Status);

            var freshRestoreCalls = 0;
            catalog.RegisterScreen<UserControl>("fresh", screen =>
            {
                screen.Title = "Fresh";
                screen.RestoreState = (_, _) =>
                {
                    freshRestoreCalls++;
                    return ValueTask.FromResult<object?>(new InvoiceState(1));
                };
            });
            var fresh = control.OpenScreenAsync("fresh").GetAwaiter().GetResult();
            Assert.Equal(ScreenOpenStatus.Opened, fresh.Status);
            Assert.Equal(0, freshRestoreCalls);

            catalog.RegisterScreen<UserControl>("broken", screen =>
            {
                screen.Title = "Broken";
                screen.ViewFactory = _ => throw new InvalidOperationException("view creation failed");
            });

            var failingControl = CreateHost(workspace, window, catalog);
            var resolutionFailure = new TaskCompletionSource<Exception>(
                TaskCreationOptions.RunContinuationsAsynchronously);
            failingControl.ContentResolutionFailed += (_, args) => resolutionFailure.TrySetResult(args.Exception);

            var committed = failingControl.OpenScreenAsync("broken").GetAwaiter().GetResult();

            Assert.Equal(ScreenOpenStatus.Opened, committed.Status);
            PumpUntil(resolutionFailure.Task);
            Assert.NotNull(resolutionFailure.Task.Result);
            Assert.Single(window.TabManager.Tabs, tab => tab.ContentKey == "broken");
        });
    }

    [Fact]
    public void RestoreState_IsSingleFlightAcrossHosts_AndWritesOneSharedStateInstance()
    {
        RunOnStaThread(() =>
        {
            var workspace = new WorkspaceManager();
            var window = workspace.CreateWindow("primary");
            var catalog = new ScreenCatalog();
            var restoreCompletion = new TaskCompletionSource<object?>(
                TaskCreationOptions.RunContinuationsAsynchronously);
            var restoreCalls = 0;
            var viewCalls = 0;
            var firstViewCreated = new TaskCompletionSource<bool>(
                TaskCreationOptions.RunContinuationsAsynchronously);
            var bothViewsCreated = new TaskCompletionSource<bool>(
                TaskCreationOptions.RunContinuationsAsynchronously);
            var reopenedViewsCreated = new TaskCompletionSource<bool>(
                TaskCreationOptions.RunContinuationsAsynchronously);

            catalog.Register(new ScreenRegistration("invoice", context =>
            {
                var count = Interlocked.Increment(ref viewCalls);
                if (count == 1)
                    firstViewCreated.TrySetResult(true);
                if (count == 2)
                    bothViewsCreated.TrySetResult(true);
                if (count == 4)
                    reopenedViewsCreated.TrySetResult(true);
                return new UserControl();
            })
            {
                Title = "Invoice",
                RestoreState = (_, _) =>
                {
                    Interlocked.Increment(ref restoreCalls);
                    return new ValueTask<object?>(restoreCompletion.Task);
                }
            });

            var tab = new WorkspaceTab("restored-invoice", "Invoice", "invoice", tabKey: "invoice:279");
            window.TabManager.Add(tab);

            var firstHost = CreateHost(workspace, window, catalog);
            var secondHost = CreateHost(workspace, window, catalog);

            Assert.Equal(1, Volatile.Read(ref restoreCalls));
            firstHost.Manager = new TabManager(); // Cancels only this host's wait, not the shared restore.

            var state = new InvoiceState(279);
            restoreCompletion.SetResult(state);
            PumpUntil(firstViewCreated.Task);
            firstHost.Manager = window.TabManager;
            PumpUntil(bothViewsCreated.Task);

            Assert.Same(state, tab.State);
            Assert.Equal(1, Volatile.Read(ref restoreCalls));
            Assert.Equal(2, Volatile.Read(ref viewCalls));

            Assert.True(window.TabManager.Remove(tab.Id));
            Assert.Same(tab, window.TabManager.ReopenLastClosed());
            PumpUntil(reopenedViewsCreated.Task);
            Assert.Same(state, tab.State);
            Assert.Equal(1, Volatile.Read(ref restoreCalls));
            GC.KeepAlive(firstHost);
            GC.KeepAlive(secondHost);

            CatalogContentResolver.ShutdownAsync(workspace).GetAwaiter().GetResult();
        });
    }

    [Fact]
    public void RestoreFailure_IsReportedAndPresentedByTheExistingContentPipeline()
    {
        RunOnStaThread(() =>
        {
            var workspace = new WorkspaceManager();
            var window = workspace.CreateWindow("primary");
            var catalog = new ScreenCatalog();
            catalog.Register(new ScreenRegistration("invoice", _ => new UserControl())
            {
                Title = "Invoice",
                RestoreState = (_, _) => ValueTask.FromException<object?>(
                    new InvalidOperationException("document no longer exists"))
            });

            var diagnostic = new TaskCompletionSource<ScreenCatalogDiagnostic>(
                TaskCreationOptions.RunContinuationsAsynchronously);
            var resolutionFailure = new TaskCompletionSource<Exception>(
                TaskCreationOptions.RunContinuationsAsynchronously);
            catalog.Diagnostic += (_, args) => diagnostic.TrySetResult(args);
            var tab = new WorkspaceTab("missing-invoice", "Invoice", "invoice", tabKey: "invoice:missing");
            window.TabManager.Add(tab);

            var control = new TabbedWorkspaceControl
            {
                WorkspaceManager = workspace,
                ScreenCatalog = catalog,
                WorkspaceWindowId = window.Id,
                FloatingWindowManager = new FloatingWindowManager(workspace, _ => new Window())
            };
            control.ContentResolutionFailed += (_, args) => resolutionFailure.TrySetResult(args.Exception);
            control.Manager = window.TabManager;

            PumpUntil(Task.WhenAll(diagnostic.Task, resolutionFailure.Task));

            Assert.Equal("RestoreStateFailed", diagnostic.Task.Result.Code);
            Assert.Contains("document no longer exists", resolutionFailure.Task.Result.Message);
            Assert.Null(tab.State);
            Assert.Equal(control.ErrorContent, control.SelectedContent);
        });
    }

    [Fact]
    public void RestoreResultCompletedAfterWorkspaceShutdown_IsDiscardedAndLibraryStateDisposed()
    {
        RunOnStaThread(() =>
        {
            var workspace = new WorkspaceManager();
            var window = workspace.CreateWindow("primary");
            var catalog = new ScreenCatalog();
            var restoreCompletions = new Dictionary<string, TaskCompletionSource<object?>>(StringComparer.Ordinal)
            {
                ["invoice:late-1"] = new(TaskCreationOptions.RunContinuationsAsynchronously),
                ["invoice:late-2"] = new(TaskCreationOptions.RunContinuationsAsynchronously)
            };
            catalog.Register(new ScreenRegistration("invoice", _ => new UserControl())
            {
                Title = "Invoice",
                RestoreState = (context, _) => new ValueTask<object?>(restoreCompletions[context.TabKey].Task)
            });

            var firstTab = new WorkspaceTab("late-invoice-1", "Invoice 1", "invoice", tabKey: "invoice:late-1");
            var secondTab = new WorkspaceTab("late-invoice-2", "Invoice 2", "invoice", tabKey: "invoice:late-2");
            window.TabManager.Add(firstTab);
            window.TabManager.Add(secondTab);

            var integration = CatalogContentResolver.GetOrCreate(workspace, catalog);
            var resolver = integration.CreateHostResolver(null);
            var firstPending = resolver.ResolveAsync(
                new WorkspaceContentRequest(firstTab, window.Id, Dispatcher.CurrentDispatcher),
                CancellationToken.None).AsTask();
            var secondPending = resolver.ResolveAsync(
                new WorkspaceContentRequest(secondTab, window.Id, Dispatcher.CurrentDispatcher),
                CancellationToken.None).AsTask();

            Assert.True(window.TabManager.Remove(firstTab.Id));
            Assert.True(window.TabManager.Remove(secondTab.Id));
            workspace.RemoveWindow(window.Id); // Removing the final logical window shuts down the workspace resolver.

            var lateState = new DisposableState();
            restoreCompletions["invoice:late-1"].SetResult(lateState);
            restoreCompletions["invoice:late-2"].SetResult(lateState);
            PumpUntil(Task.WhenAll(
                firstPending.ContinueWith(_ => true, TaskScheduler.Default),
                secondPending.ContinueWith(_ => true, TaskScheduler.Default)));

            Assert.Null(firstTab.State);
            Assert.Null(secondTab.State);
            Assert.Equal(1, lateState.DisposeCount);
            Assert.True(firstPending.IsCanceled ||
                firstPending.Exception?.GetBaseException() is OperationCanceledException);
            Assert.True(secondPending.IsCanceled ||
                secondPending.Exception?.GetBaseException() is OperationCanceledException);
        });
    }

    [Fact]
    public void ReusedTabId_RebindsRegistrationAndRestoreSingleFlightToTheNewTabInstance()
    {
        RunOnStaThread(() =>
        {
            var workspace = new WorkspaceManager();
            var window = workspace.CreateWindow("primary");
            var oldRestoreCompletion = new TaskCompletionSource<object?>(
                TaskCreationOptions.RunContinuationsAsynchronously);
            var newRestoreCompletion = new TaskCompletionSource<object?>(
                TaskCreationOptions.RunContinuationsAsynchronously);
            var oldRestoreStarted = new TaskCompletionSource<bool>(
                TaskCreationOptions.RunContinuationsAsynchronously);
            var newRestoreStarted = new TaskCompletionSource<bool>(
                TaskCreationOptions.RunContinuationsAsynchronously);
            var oldRestoreCalls = 0;
            var newRestoreCalls = 0;

            var catalog = new ScreenCatalog();
            catalog.Register(new ScreenRegistration(
                "old-screen",
                _ => new UserControl { Tag = "old" },
                "old")
            {
                Title = "Old",
                RestoreState = (_, _) =>
                {
                    Interlocked.Increment(ref oldRestoreCalls);
                    oldRestoreStarted.TrySetResult(true);
                    return new ValueTask<object?>(oldRestoreCompletion.Task);
                }
            });
            var newViewCreated = new TaskCompletionSource<UserControl>(
                TaskCreationOptions.RunContinuationsAsynchronously);
            catalog.Register(new ScreenRegistration(
                "new-screen",
                _ =>
                {
                    var view = new UserControl { Tag = "new" };
                    newViewCreated.TrySetResult(view);
                    return view;
                },
                "new")
            {
                Title = "New",
                RestoreState = (_, _) =>
                {
                    Interlocked.Increment(ref newRestoreCalls);
                    newRestoreStarted.TrySetResult(true);
                    return new ValueTask<object?>(newRestoreCompletion.Task);
                }
            });

            var oldTab = new WorkspaceTab("reused-tab-id", "Old", "old", tabKey: "old-key");
            window.TabManager.Add(oldTab);
            var newTab = new WorkspaceTab("reused-tab-id", "New", "new", tabKey: "new-key");
            window.TabManager.TabRemoved += (_, removedTab) =>
            {
                if (ReferenceEquals(removedTab, oldTab))
                    window.TabManager.Add(newTab);
            };
            var control = new TabbedWorkspaceControl
            {
                WorkspaceManager = workspace,
                ScreenCatalog = catalog,
                WorkspaceWindowId = window.Id,
                FloatingWindowManager = new FloatingWindowManager(workspace, _ => new Window())
            };
            control.Manager = window.TabManager;
            var resolutionFailure = new TaskCompletionSource<Exception>(
                TaskCreationOptions.RunContinuationsAsynchronously);
            control.ContentResolutionFailed += (_, args) =>
                resolutionFailure.TrySetResult(args.Exception);
            PumpUntil(oldRestoreStarted.Task);

            Assert.True(window.TabManager.Remove(oldTab.Id));
            PumpUntil(newRestoreStarted.Task);

            var oldState = new DisposableState();
            var newState = new DisposableState();
            oldRestoreCompletion.SetResult(oldState);
            newRestoreCompletion.SetResult(newState);

            // Observe the resolver's two meaningful outcomes directly: a successfully created view
            // or the host's explicit content-resolution failure event. Do not gate this test on
            // DependencyPropertyDescriptor notifications for the read-only SelectedContent DP.
            PumpUntil(Task.WhenAny(newViewCreated.Task, resolutionFailure.Task));
            if (resolutionFailure.Task.IsCompleted)
            {
                var exception = resolutionFailure.Task.GetAwaiter().GetResult();
                Assert.Fail($"Content resolution failed before the new view was created: {exception}");
            }

            var expectedView = newViewCreated.Task.GetAwaiter().GetResult();
            // The factory signal is raised before the resolver continuation commits the
            // resolved view to SelectedContent. Wait for that observable host state rather
            // than assuming the asynchronous continuation has already run.
            PumpUntil(
                () => ReferenceEquals(expectedView, control.SelectedContent),
                resolutionFailure.Task);
            Assert.Same(expectedView, control.SelectedContent);
            PumpUntil(oldState.Disposed.Task);

            Assert.Equal(1, Volatile.Read(ref oldRestoreCalls));
            Assert.Equal(1, Volatile.Read(ref newRestoreCalls));
            Assert.Null(oldTab.State);
            Assert.Same(newState, newTab.State);
            Assert.Equal(1, oldState.DisposeCount);
            Assert.Equal(0, newState.DisposeCount);
            Assert.Equal("new", Assert.IsType<UserControl>(control.SelectedContent).Tag);

            Assert.True(window.TabManager.Remove(newTab.Id));
            workspace.RemoveWindow(window.Id);
            PumpUntil(Task.WhenAll(oldState.Disposed.Task, newState.Disposed.Task));
            Assert.Equal(1, oldState.DisposeCount);
            Assert.Equal(1, newState.DisposeCount);
        });
    }

    [Fact]
    public void SwappingPrimaryManager_DoesNotShutdownResolverForOtherLogicalWindows()
    {
        RunOnStaThread(() =>
        {
            var oldWorkspace = new WorkspaceManager();
            var catalog = new ScreenCatalog();
            catalog.RegisterScreen<UserControl>("shared-screen", screen => screen.Title = "Shared");

            var primary = new TabbedWindow(oldWorkspace) { ScreenCatalog = catalog };
            var otherWindow = oldWorkspace.CreateWindow("other");
            var otherHost = new TabbedWorkspaceControl
            {
                WorkspaceManager = oldWorkspace,
                ScreenCatalog = catalog,
                WorkspaceWindowId = otherWindow.Id
            };
            otherHost.Manager = otherWindow.TabManager;
            var opened = otherHost.OpenScreenAsync("shared-screen").GetAwaiter().GetResult();
            Assert.Equal(ScreenOpenStatus.Opened, opened.Status);

            var resolver = CatalogContentResolver.GetOrCreate(oldWorkspace, catalog);
            Assert.False(resolver.IsShuttingDown);

            primary.WorkspaceManager = new WorkspaceManager();

            Assert.Same(resolver, CatalogContentResolver.GetOrCreate(oldWorkspace, catalog));
            Assert.False(resolver.IsShuttingDown);

            Assert.True(otherWindow.TabManager.Remove(opened.Tab!.Id));
            oldWorkspace.RemoveWindow(otherWindow.Id);
            Assert.True(resolver.IsShuttingDown);
            primary.FloatingWindowManager.Shutdown();
        });
    }

    [Fact]
    public void TabbedWindow_CreatesDefaultCatalog_AndFloatingHostsUseInjectedCatalog()
    {
        RunOnStaThread(() =>
        {
            Assert.NotNull(new TabbedWorkspaceControl().ScreenCatalog);
            var window = new TabbedWindow();
            Assert.NotNull(window.ScreenCatalog);

            var sharedCatalog = new ScreenCatalog();
            sharedCatalog.RegisterScreen<UserControl>("home", screen => screen.Title = "Home");
            window.ScreenCatalog = sharedCatalog;

            var opened = window.OpenScreenAsync("home").GetAwaiter().GetResult();
            Assert.Equal(ScreenOpenStatus.Opened, opened.Status);

            var floating = Assert.IsType<TabbedWindow>(window.FloatingWindowManager.TearOffTab(
                window.WorkspaceWindow.Id,
                opened.Tab!.Id,
                activate: false));

            Assert.Same(sharedCatalog, floating.ScreenCatalog);
            var fromFloating = floating.OpenScreenAsync("home").GetAwaiter().GetResult();
            Assert.Equal(ScreenOpenStatus.ActivatedExisting, fromFloating.Status);
            Assert.Same(opened.Tab, fromFloating.Tab);

            window.FloatingWindowManager.Shutdown();
        });
    }

    [Fact]
    public void OpenScreenAsync_PreCancelledTokenDoesNotCreateATabOrInvokeFactories()
    {
        RunOnStaThread(() =>
        {
            var workspace = new WorkspaceManager();
            var window = workspace.CreateWindow("primary");
            var catalog = new ScreenCatalog();
            var stateFactoryCalls = 0;
            var viewFactoryCalls = 0;
            catalog.RegisterScreen<UserControl>("home", screen =>
            {
                screen.Title = "Home";
                screen.StateFactory = _ =>
                {
                    stateFactoryCalls++;
                    return new InvoiceState(1);
                };
                screen.ViewFactory = _ =>
                {
                    viewFactoryCalls++;
                    return new UserControl();
                };
            });

            var host = CreateHost(workspace, window, catalog);
            try
            {
                using var cancellation = new CancellationTokenSource();
                cancellation.Cancel();

                var result = host.OpenScreenAsync("home", cancellationToken: cancellation.Token)
                    .GetAwaiter().GetResult();

                Assert.Equal(ScreenOpenStatus.Cancelled, result.Status);
                Assert.Empty(window.TabManager.Tabs);
                Assert.Single(workspace.Windows);
                Assert.Equal(0, stateFactoryCalls);
                Assert.Equal(0, viewFactoryCalls);
            }
            finally
            {
                host.FloatingWindowManager!.Shutdown();
            }
        });
    }

    [Fact]
    public void SharedWorkspace_RejectsCatalogReplacementAndKeepsEmbeddedRestoreOnTheSharedCatalog()
    {
        RunOnStaThread(() =>
        {
            var workspace = new WorkspaceManager();
            var primaryCatalog = new ScreenCatalog();
            var replacementCatalog = new ScreenCatalog();
            var restoredViewCreated = new TaskCompletionSource<UserControl>(
                TaskCreationOptions.RunContinuationsAsynchronously);
            var primaryRestoreCalls = 0;
            var replacementRestoreCalls = 0;

            primaryCatalog.Register(new ScreenRegistration(
                "home",
                _ => new UserControl { Tag = "primary-catalog" },
                "home-content")
            {
                Title = "Home",
                Icon = ScreenIcon.FromResource("PrimaryHomeIcon")
            });
            primaryCatalog.Register(new ScreenRegistration(
                "restored-screen",
                _ =>
                {
                    var view = new UserControl { Tag = "primary-catalog" };
                    restoredViewCreated.TrySetResult(view);
                    return view;
                },
                "shared-restored-content")
            {
                Title = "Restored",
                RestoreState = (_, _) =>
                {
                    Interlocked.Increment(ref primaryRestoreCalls);
                    return ValueTask.FromResult<object?>(new InvoiceState(1));
                }
            });

            replacementCatalog.Register(new ScreenRegistration(
                "restored-screen",
                _ => new UserControl { Tag = "replacement-catalog" },
                "shared-restored-content")
            {
                Title = "Different Restored",
                Icon = ScreenIcon.FromResource("ReplacementIcon"),
                RestoreState = (_, _) =>
                {
                    Interlocked.Increment(ref replacementRestoreCalls);
                    return ValueTask.FromResult<object?>(new InvoiceState(2));
                }
            });
            replacementCatalog.Register(new ScreenRegistration(
                "home",
                _ => new UserControl(),
                "home-content")
            {
                Title = "Different Home",
                Icon = ScreenIcon.FromResource("ReplacementHomeIcon")
            });
            replacementCatalog.Register(new ScreenRegistration(
                "replacement-only",
                _ => new UserControl(),
                "replacement-only-content")
            {
                Title = "Replacement only"
            });

            var primary = new TabbedWindow(workspace) { ScreenCatalog = primaryCatalog };
            var embeddedWindow = workspace.CreateWindow("embedded");
            var embeddedHost = CreateHost(workspace, embeddedWindow, primaryCatalog);
            var opened = primary.OpenScreenAsync("home").GetAwaiter().GetResult();
            Assert.Equal(ScreenOpenStatus.Opened, opened.Status);

            Assert.Throws<InvalidOperationException>(() => embeddedHost.ScreenCatalog = replacementCatalog);
            Assert.Same(primaryCatalog, embeddedHost.ScreenCatalog);
            Assert.Throws<InvalidOperationException>(() => primary.ScreenCatalog = replacementCatalog);
            Assert.Same(primaryCatalog, primary.ScreenCatalog);
            Assert.Same(primaryCatalog, primary.Workspace.ScreenCatalog);

            var primaryIcon = new DrawingImage();
            var replacementIcon = new DrawingImage();
            var header = new TabHeader();
            header.Resources["PrimaryHomeIcon"] = primaryIcon;
            header.Resources["ReplacementHomeIcon"] = replacementIcon;
            header.ScreenCatalog = embeddedHost.ScreenCatalog;
            header.Tab = opened.Tab!;
            var headerWindow = new Window { Content = header };
            headerWindow.Show();
            Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
            Assert.Same(primaryIcon, Assert.IsType<Image>(header.ResolvedIcon).Source);
            headerWindow.Close();

            var restoredTab = new WorkspaceTab(
                "restored-tab",
                "Restored",
                "shared-restored-content",
                tabKey: "restored:1");
            embeddedWindow.TabManager.Add(restoredTab);
            PumpUntil(restoredViewCreated.Task);

            Assert.Same(primaryCatalog, embeddedHost.ScreenCatalog);
            Assert.Equal(1, Volatile.Read(ref primaryRestoreCalls));
            Assert.Equal(0, Volatile.Read(ref replacementRestoreCalls));
            Assert.Equal("primary-catalog", restoredViewCreated.Task.Result.Tag);
            Assert.Same(restoredViewCreated.Task.Result, embeddedHost.SelectedContent);
            Assert.Throws<KeyNotFoundException>(() =>
                embeddedHost.OpenScreenAsync("replacement-only").GetAwaiter().GetResult());

            CatalogContentResolver.ShutdownAsync(workspace).GetAwaiter().GetResult();
            primary.FloatingWindowManager.Shutdown();
        });
    }

    [Fact]
    public void DefaultHeader_RendersCatalogIcon_AndConsumerTemplateTakesOverHeaderContent()
    {
        RunOnStaThread(() =>
        {
            var catalog = new ScreenCatalog();
            catalog.Register(new ScreenRegistration("home", _ => new UserControl())
            {
                Title = "Home",
                Icon = ScreenIcon.FromResource("HomeIcon")
            });

            var header = new TabHeader();
            header.Resources["HomeIcon"] = new DrawingImage();
            header.ScreenCatalog = catalog;
            header.Tab = new WorkspaceTab("home-tab", "Home", "home");
            var hostWindow = new Window { Content = header };
            hostWindow.Show();
            Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
            Assert.IsType<Image>(header.ResolvedIcon);
            Assert.Equal(Visibility.Visible, header.IconVisibility);
            var updatedSource = new DrawingImage();
            header.Resources["HomeIcon"] = updatedSource;
            Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
            Assert.Same(updatedSource, ((Image)header.ResolvedIcon!).Source);
            hostWindow.Close();

            header.ItemTemplate = new DataTemplate();
            Assert.Null(header.ResolvedIcon);
            Assert.Equal(Visibility.Collapsed, header.IconVisibility);
        });
    }

    private static TabbedWorkspaceControl CreateHost(
        WorkspaceManager workspace,
        WorkspaceWindow window,
        ScreenCatalog catalog)
    {
        var floatingWindowManager = new FloatingWindowManager(workspace, _ => new Window());
        return new TabbedWorkspaceControl
        {
            ScreenCatalog = catalog,
            WorkspaceManager = workspace,
            WorkspaceWindowId = window.Id,
            FloatingWindowManager = floatingWindowManager,
            Manager = window.TabManager
        };
    }

    private static void PumpUntil(Func<bool> condition, Task<Exception> failureTask)
    {
        if (condition())
            return;

        if (failureTask.IsCompleted)
            throw new InvalidOperationException(
                "Content resolution failed before the expected host state was reached.",
                failureTask.GetAwaiter().GetResult());

        var dispatcher = Dispatcher.CurrentDispatcher;
        var frame = new DispatcherFrame();
        var timedOut = false;
        var poll = new DispatcherTimer(DispatcherPriority.Background, dispatcher)
        {
            Interval = TimeSpan.FromMilliseconds(10)
        };
        var timeout = new DispatcherTimer(DispatcherPriority.Background, dispatcher)
        {
            Interval = TimeSpan.FromSeconds(60)
        };

        void StopWaiting()
        {
            poll.Stop();
            timeout.Stop();
            frame.Continue = false;
        }

        poll.Tick += (_, _) =>
        {
            if (condition() || failureTask.IsCompleted)
                StopWaiting();
        };
        timeout.Tick += (_, _) =>
        {
            timedOut = true;
            StopWaiting();
        };

        poll.Start();
        timeout.Start();
        Dispatcher.PushFrame(frame);

        if (failureTask.IsCompleted)
            throw new InvalidOperationException(
                "Content resolution failed before the expected host state was reached.",
                failureTask.GetAwaiter().GetResult());

        if (timedOut && !condition())
            throw new TimeoutException(
                "The WPF host did not reach the expected state before the integration-test timeout.");
    }

    private static void PumpUntil(Task task)
    {
        if (task.IsCompleted)
        {
            task.GetAwaiter().GetResult();
            return;
        }

        var dispatcher = Dispatcher.CurrentDispatcher;
        var frame = new DispatcherFrame();
        var timedOut = false;
        var timeout = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(60)
        };
        timeout.Tick += (_, _) =>
        {
            timedOut = true;
            timeout.Stop();
            frame.Continue = false;
        };
        timeout.Start();

        _ = task.ContinueWith(
            _ => dispatcher.BeginInvoke(new Action(() => frame.Continue = false)),
            CancellationToken.None,
            TaskContinuationOptions.ExecuteSynchronously,
            TaskScheduler.Default);
        Dispatcher.PushFrame(frame);
        timeout.Stop();

        if (timedOut && !task.IsCompleted)
            throw new TimeoutException("A WPF integration test timed out while waiting for an asynchronous operation.");

        task.GetAwaiter().GetResult();
    }

    private sealed record InvoiceParameters(int Id);
    private sealed record InvoiceState(int Id);

    private sealed class DisposableState : IDisposable
    {
        public int DisposeCount { get; private set; }
        public TaskCompletionSource<bool> Disposed { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public void Dispose()
        {
            DisposeCount++;
            Disposed.TrySetResult(true);
        }
    }

    private static void RunOnStaThread(Action action)
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                var dispatcher = Dispatcher.CurrentDispatcher;
                SynchronizationContext.SetSynchronizationContext(
                    new DispatcherSynchronizationContext(dispatcher));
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
