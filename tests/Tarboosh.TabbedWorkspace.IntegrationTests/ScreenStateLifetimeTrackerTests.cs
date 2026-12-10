using System.Windows.Controls;
using Tarboosh.TabbedWorkspace;
using Tarboosh.TabbedWorkspace.Models;
using Tarboosh.UI;
using Xunit;

namespace Tarboosh.TabbedWorkspace.IntegrationTests;

public sealed class ScreenStateLifetimeTrackerTests
{
    [Fact]
    public void FactoryState_IsRetainedForReopen_AndDisposedExactlyOnceAfterHistoryRelease()
    {
        RunOnStaThread(() =>
        {
            var workspace = new WorkspaceManager();
            var window = workspace.CreateWindow("primary");
            var catalog = new ScreenCatalog();
            var tracker = new ScreenStateLifetimeTracker(workspace, catalog);
            var state = new CountingState();
            var factoryCalls = 0;
            var restoreCalls = 0;
            var registration = new ScreenRegistration("invoice", _ => new TestView())
            {
                Title = "Invoice",
                StateFactory = _ =>
                {
                    factoryCalls++;
                    return state;
                },
                RestoreState = (_, _) =>
                {
                    restoreCalls++;
                    return ValueTask.FromResult<object?>(state);
                }
            };
            var tab = CreateTab("invoice-1", registration.StateFactory!(null)!);
            tracker.Track(tab, registration, ScreenStateSource.StateFactory);
            window.TabManager.Add(tab);

            Assert.True(window.TabManager.Remove(tab.Id));
            Assert.Equal(0, state.DisposeCount);

            var reopened = window.TabManager.ReopenLastClosed();

            Assert.Same(tab, reopened);
            Assert.Same(state, reopened!.State);
            Assert.Equal(0, state.DisposeCount);

            Assert.True(window.TabManager.Remove(tab.Id));
            Assert.True(window.TabManager.ClearRecentlyClosed());
            tracker.WaitForPendingDisposalsAsync().GetAwaiter().GetResult();

            Assert.Equal(1, state.DisposeCount);
            Assert.Equal(1, factoryCalls);
            Assert.Equal(0, restoreCalls);
            Assert.False(window.TabManager.ClearRecentlyClosed());
            Assert.True(workspace.RemoveWindow(window.Id));
            Assert.Equal(1, state.DisposeCount);

            tracker.DisposeAsync().AsTask().GetAwaiter().GetResult();
        });
    }

    [Fact]
    public void Ownership_IsInferredFromStateSource_AndExplicitRegistrationValueWins()
    {
        RunOnStaThread(() =>
        {
            var workspace = new WorkspaceManager();
            var window = workspace.CreateWindow("primary");
            window.TabManager.RecentlyClosedLimit = 0;
            var tracker = new ScreenStateLifetimeTracker(workspace, new ScreenCatalog());

            var factoryState = new CountingState();
            var parameterState = new CountingState();
            var restoredState = new CountingState();
            var explicitConsumerState = new CountingState();
            var explicitLibraryState = new CountingState();

            var tabs = new[]
            {
                (CreateTab("factory", factoryState), CreateRegistration("factory"), ScreenStateSource.StateFactory),
                (CreateTab("parameters", parameterState), CreateRegistration("parameters"), ScreenStateSource.Parameters),
                (CreateTab("restored", restoredState), CreateRegistration("restored"), ScreenStateSource.RestoreState),
                (CreateTab("explicit-consumer", explicitConsumerState),
                    CreateRegistration("explicit-consumer", ScreenStateOwnership.Consumer), ScreenStateSource.StateFactory),
                (CreateTab("explicit-library", explicitLibraryState),
                    CreateRegistration("explicit-library", ScreenStateOwnership.Library), ScreenStateSource.Parameters)
            };

            foreach (var (tab, registration, source) in tabs)
            {
                tracker.Track(tab, registration, source);
                window.TabManager.Add(tab, activate: false);
            }

            foreach (var (tab, _, _) in tabs)
                Assert.True(window.TabManager.Remove(tab.Id));

            tracker.WaitForPendingDisposalsAsync().GetAwaiter().GetResult();

            Assert.Equal(1, factoryState.DisposeCount);
            Assert.Equal(0, parameterState.DisposeCount);
            Assert.Equal(1, restoredState.DisposeCount);
            Assert.Equal(0, explicitConsumerState.DisposeCount);
            Assert.Equal(1, explicitLibraryState.DisposeCount);

            tracker.DisposeAsync().AsTask().GetAwaiter().GetResult();
        });
    }

    [Fact]
    public void TransferBetweenWorkspaceWindows_DoesNotEndStateLifetime()
    {
        RunOnStaThread(() =>
        {
            var workspace = new WorkspaceManager();
            var source = workspace.CreateWindow("source");
            var destination = workspace.CreateWindow("destination");
            var tracker = new ScreenStateLifetimeTracker(workspace, new ScreenCatalog());
            var state = new CountingState();
            var tab = CreateTab("transferred", state);
            tracker.Track(tab, CreateRegistration("transferred"), ScreenStateSource.StateFactory);
            source.TabManager.Add(tab);

            Assert.True(workspace.TransferTab(source.Id, destination.Id, tab.Id));
            Assert.Same(tab, Assert.Single(destination.TabManager.Tabs));
            Assert.Equal(0, state.DisposeCount);

            Assert.True(destination.TabManager.Remove(tab.Id));
            Assert.Equal(0, state.DisposeCount);
            Assert.True(destination.TabManager.ClearRecentlyClosed());
            tracker.WaitForPendingDisposalsAsync().GetAwaiter().GetResult();

            Assert.Equal(1, state.DisposeCount);
            tracker.DisposeAsync().AsTask().GetAwaiter().GetResult();
        });
    }

    [Fact]
    public void RecentlyClosedLimitEviction_DisposesOnlyTheEvictedState()
    {
        RunOnStaThread(() =>
        {
            var workspace = new WorkspaceManager();
            var window = workspace.CreateWindow("primary");
            window.TabManager.RecentlyClosedLimit = 1;
            var tracker = new ScreenStateLifetimeTracker(workspace, new ScreenCatalog());
            var firstState = new CountingState();
            var secondState = new CountingState();
            var first = CreateTab("first", firstState);
            var second = CreateTab("second", secondState);
            tracker.Track(first, CreateRegistration("first"), ScreenStateSource.StateFactory);
            tracker.Track(second, CreateRegistration("second"), ScreenStateSource.StateFactory);
            window.TabManager.Add(first);
            window.TabManager.Add(second, activate: false);

            Assert.True(window.TabManager.Remove(first.Id));
            Assert.Equal(0, firstState.DisposeCount);
            Assert.True(window.TabManager.Remove(second.Id));
            tracker.WaitForPendingDisposalsAsync().GetAwaiter().GetResult();

            Assert.Equal(1, firstState.DisposeCount);
            Assert.Equal(0, secondState.DisposeCount);
            Assert.Same(second, Assert.Single(window.TabManager.RecentlyClosedTabs));

            window.TabManager.ClearRecentlyClosed();
            tracker.WaitForPendingDisposalsAsync().GetAwaiter().GetResult();
            Assert.Equal(1, secondState.DisposeCount);

            tracker.DisposeAsync().AsTask().GetAwaiter().GetResult();
        });
    }

    [Fact]
    public void RemovingWindow_ReleasesItsRecentlyClosedState()
    {
        RunOnStaThread(() =>
        {
            var workspace = new WorkspaceManager();
            var window = workspace.CreateWindow("primary");
            var tracker = new ScreenStateLifetimeTracker(workspace, new ScreenCatalog());
            var state = new CountingState();
            var tab = CreateTab("closed", state);
            tracker.Track(tab, CreateRegistration("closed"), ScreenStateSource.StateFactory);
            window.TabManager.Add(tab);
            Assert.True(window.TabManager.Remove(tab.Id));
            Assert.Equal(0, state.DisposeCount);

            Assert.True(workspace.RemoveWindow(window.Id));
            tracker.WaitForPendingDisposalsAsync().GetAwaiter().GetResult();

            Assert.Equal(1, state.DisposeCount);
            tracker.DisposeAsync().AsTask().GetAwaiter().GetResult();
        });
    }

    [Fact]
    public void WorkspaceShutdown_ReleasesStatesRetainedOnlyByRecentlyClosedHistory()
    {
        RunOnStaThread(() =>
        {
            var workspace = new WorkspaceManager();
            var window = workspace.CreateWindow("primary");
            var tracker = new ScreenStateLifetimeTracker(workspace, new ScreenCatalog());
            var state = new CountingState();
            var tab = CreateTab("closed", state);
            tracker.Track(tab, CreateRegistration("closed"), ScreenStateSource.StateFactory);
            window.TabManager.Add(tab);
            Assert.True(window.TabManager.Remove(tab.Id));
            Assert.Equal(0, state.DisposeCount);

            Assert.True(workspace.CloseAllWindowsAsync().GetAwaiter().GetResult());
            tracker.WaitForPendingDisposalsAsync().GetAwaiter().GetResult();

            Assert.Empty(workspace.Windows);
            Assert.Equal(1, state.DisposeCount);
            tracker.DisposeAsync().AsTask().GetAwaiter().GetResult();
        });
    }

    [Fact]
    public void SharedState_IsDisposedOnlyAfterTheLastTrackedTabEnds()
    {
        RunOnStaThread(() =>
        {
            var workspace = new WorkspaceManager();
            var window = workspace.CreateWindow("primary");
            window.TabManager.RecentlyClosedLimit = 0;
            var tracker = new ScreenStateLifetimeTracker(workspace, new ScreenCatalog());
            var sharedState = new CountingState();
            var registration = CreateRegistration("shared");
            var first = CreateTab("first", sharedState);
            var second = CreateTab("second", sharedState);
            tracker.Track(first, registration, ScreenStateSource.StateFactory);
            tracker.Track(second, registration, ScreenStateSource.StateFactory);
            window.TabManager.Add(first);
            window.TabManager.Add(second, activate: false);

            Assert.True(window.TabManager.Remove(first.Id));
            Assert.Equal(0, sharedState.DisposeCount);
            Assert.True(window.TabManager.Remove(second.Id));
            tracker.WaitForPendingDisposalsAsync().GetAwaiter().GetResult();

            Assert.Equal(1, sharedState.DisposeCount);
            tracker.DisposeAsync().AsTask().GetAwaiter().GetResult();
        });
    }

    [Fact]
    public void DisposalFailure_IsDiagnosticAndDoesNotBlockOtherStateDisposals()
    {
        RunOnStaThread(() =>
        {
            var workspace = new WorkspaceManager();
            var window = workspace.CreateWindow("primary");
            window.TabManager.RecentlyClosedLimit = 0;
            var catalog = new ScreenCatalog();
            var diagnostics = new List<ScreenCatalogDiagnostic>();
            var laterDiagnosticHandlerCalled = false;
            catalog.Diagnostic += (_, diagnostic) => diagnostics.Add(diagnostic);
            catalog.Diagnostic += (_, _) => throw new InvalidOperationException("Diagnostic observer failure.");
            catalog.Diagnostic += (_, _) => laterDiagnosticHandlerCalled = true;
            var tracker = new ScreenStateLifetimeTracker(workspace, catalog);
            var failingState = new CountingState(throwOnDispose: true);
            var succeedingState = new CountingState();
            var failingTab = CreateTab("failing", failingState);
            var succeedingTab = CreateTab("succeeding", succeedingState);
            tracker.Track(failingTab, CreateRegistration("failing"), ScreenStateSource.StateFactory);
            tracker.Track(succeedingTab, CreateRegistration("succeeding"), ScreenStateSource.StateFactory);
            window.TabManager.Add(failingTab);
            window.TabManager.Add(succeedingTab, activate: false);

            Assert.True(window.TabManager.Remove(failingTab.Id));
            Assert.True(window.TabManager.Remove(succeedingTab.Id));
            tracker.WaitForPendingDisposalsAsync().GetAwaiter().GetResult();

            var diagnostic = Assert.Single(diagnostics);
            Assert.Equal("StateDisposalFailed", diagnostic.Code);
            Assert.Equal("failing", diagnostic.ScreenKey);
            Assert.Equal(failingTab.TabKey, diagnostic.TabKey);
            Assert.IsType<InvalidOperationException>(diagnostic.Exception);
            Assert.True(laterDiagnosticHandlerCalled);
            Assert.Equal(1, failingState.DisposeCount);
            Assert.Equal(1, succeedingState.DisposeCount);

            tracker.DisposeAsync().AsTask().GetAwaiter().GetResult();
        });
    }

    [Fact]
    public void AsyncDisposableState_IsAwaitedAndFailureIsReported()
    {
        RunOnStaThread(() =>
        {
            var workspace = new WorkspaceManager();
            var window = workspace.CreateWindow("primary");
            window.TabManager.RecentlyClosedLimit = 0;
            var catalog = new ScreenCatalog();
            ScreenCatalogDiagnostic? diagnostic = null;
            catalog.Diagnostic += (_, value) => diagnostic = value;
            var tracker = new ScreenStateLifetimeTracker(workspace, catalog);
            var state = new AsyncFailingState();
            var tab = CreateTab("async-state", state);
            tracker.Track(tab, CreateRegistration("async-state"), ScreenStateSource.RestoreState);
            window.TabManager.Add(tab);

            Assert.True(window.TabManager.Remove(tab.Id));
            tracker.WaitForPendingDisposalsAsync().GetAwaiter().GetResult();

            Assert.Equal(1, state.DisposeCount);
            Assert.NotNull(diagnostic);
            Assert.Equal("StateDisposalFailed", diagnostic!.Code);
            tracker.DisposeAsync().AsTask().GetAwaiter().GetResult();
        });
    }

    private static WorkspaceTab CreateTab(string id, object state) =>
        new(id, id, $"content.{id}", state);

    private static ScreenRegistration CreateRegistration(
        string key,
        ScreenStateOwnership? ownership = null) =>
        new(key, _ => new TestView())
        {
            Title = key,
            StateOwnership = ownership
        };

    private sealed class TestView : UserControl { }

    private sealed class CountingState(bool throwOnDispose = false) : IDisposable
    {
        public int DisposeCount { get; private set; }

        public void Dispose()
        {
            DisposeCount++;
            if (throwOnDispose)
                throw new InvalidOperationException("State disposal failed.");
        }
    }

    private sealed class AsyncFailingState : IAsyncDisposable
    {
        public int DisposeCount { get; private set; }

        public ValueTask DisposeAsync()
        {
            DisposeCount++;
            return ValueTask.FromException(new InvalidOperationException("Async state disposal failed."));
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
