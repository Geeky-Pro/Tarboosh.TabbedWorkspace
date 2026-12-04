using System.Threading;
using System.Windows;
using System.Windows.Threading;
using Tarboosh.TabbedWorkspace;
using Tarboosh.TabbedWorkspace.Models;
using Tarboosh.UI.Content;
using TabbedWorkspaceControl = Tarboosh.UI.Controls.TabbedWorkspace;
using Xunit;

namespace Tarboosh.TabbedWorkspace.IntegrationTests;

public sealed class TabbedWorkspaceContentResolverTests
{
    [Fact]
    public void Resolver_CachesPerHostAndDisposesHostOwnedContentWhenTabLeaves()
    {
        RunOnStaThread(() =>
        {
            var manager = new TabManager();
            var first = new WorkspaceTab("first", "First", "screen.first");
            var second = new WorkspaceTab("second", "Second", "screen.second");
            manager.Add(first);
            manager.Add(second, activate: false);

            var resolutions = new Dictionary<string, DisposableContent>();
            var resolver = new DelegateResolver((request, _) =>
            {
                var content = new DisposableContent(request.Tab.Id);
                resolutions.Add(request.Tab.Id, content);
                return ValueTask.FromResult(new WorkspaceContentResolution(
                    content,
                    WorkspaceContentOwnership.Host));
            });

            var workspace = new TabbedWorkspaceControl
            {
                ContentCachePolicy = WorkspaceContentCachePolicy.PerHost,
                ContentResolver = resolver,
                Manager = manager
            };

            Assert.Same(resolutions["first"], workspace.SelectedContent);

            manager.Activate(second.Id);
            Assert.Same(resolutions["second"], workspace.SelectedContent);

            manager.Activate(first.Id);
            Assert.Same(resolutions["first"], workspace.SelectedContent);
            Assert.Equal(2, resolutions.Count);

            Assert.True(manager.CloseAsync(first.Id).AsTask().GetAwaiter().GetResult());
            Assert.True(resolutions["first"].IsDisposed);

            workspace.Manager = new TabManager();
            Assert.True(resolutions["second"].IsDisposed);
        });
    }

    [Fact]
    public void ResolverFailure_UsesErrorContentAndRaisesDiagnosticEvent()
    {
        RunOnStaThread(() =>
        {
            var manager = new TabManager();
            var tab = new WorkspaceTab("broken", "Broken", "screen.broken");
            manager.Add(tab);
            var failure = new InvalidOperationException("Resolver failed.");
            var resolver = new DelegateResolver((_, _) =>
                ValueTask.FromException<WorkspaceContentResolution>(failure));

            var workspace = new TabbedWorkspaceControl
            {
                ErrorContent = "Custom error",
                ContentResolver = resolver
            };
            WorkspaceContentResolutionFailedEventArgs? reported = null;
            workspace.ContentResolutionFailed += (_, args) => reported = args;
            workspace.Manager = manager;

            Assert.Equal("Custom error", workspace.SelectedContent);
            Assert.NotNull(reported);
            Assert.Same(tab, reported!.Tab);
            Assert.Same(failure, reported.Exception);
        });
    }

    [Fact]
    public void Resolver_CancelsPreviousRequestAndDisposesItsStaleHostOwnedResult()
    {
        RunOnStaThread(() =>
        {
            var manager = new TabManager();
            var first = new WorkspaceTab("first", "First", "screen.first");
            var second = new WorkspaceTab("second", "Second", "screen.second");
            manager.Add(first);
            manager.Add(second, activate: false);

            var pending = new TaskCompletionSource<WorkspaceContentResolution>();
            CancellationToken firstToken = default;
            var secondContent = new DisposableContent("second");
            var resolver = new DelegateResolver((request, cancellationToken) =>
            {
                if (request.Tab.Id == first.Id)
                {
                    firstToken = cancellationToken;
                    return new ValueTask<WorkspaceContentResolution>(pending.Task);
                }

                return ValueTask.FromResult(new WorkspaceContentResolution(secondContent));
            });

            var workspace = new TabbedWorkspaceControl
            {
                ContentResolver = resolver,
                Manager = manager
            };

            manager.Activate(second.Id);
            Assert.True(firstToken.IsCancellationRequested);
            Assert.Same(secondContent, workspace.SelectedContent);

            var staleContent = new DisposableContent("stale-first");
            pending.SetResult(new WorkspaceContentResolution(staleContent, WorkspaceContentOwnership.Host));
            DrainDispatcher();

            Assert.True(staleContent.IsDisposed);
            Assert.Same(secondContent, workspace.SelectedContent);
        });
    }

    [Fact]
    public void Resolver_ClosesTabDuringLoadAndDisposesLateHostOwnedResult()
    {
        RunOnStaThread(() =>
        {
            var manager = new TabManager();
            var tab = new WorkspaceTab("closing", "Closing", "screen.closing");
            manager.Add(tab);
            var pending = new TaskCompletionSource<WorkspaceContentResolution>(
                TaskCreationOptions.RunContinuationsAsynchronously);
            var resolver = new DelegateResolver((_, _) =>
                new ValueTask<WorkspaceContentResolution>(pending.Task));
            var workspace = new TabbedWorkspaceControl
            {
                ContentResolver = resolver,
                EmptyContent = "Workspace empty",
                Manager = manager
            };

            Assert.Equal("Loading…", workspace.SelectedContent);
            Assert.True(manager.CloseAsync(tab.Id).AsTask().GetAwaiter().GetResult());
            Assert.Equal("Workspace empty", workspace.SelectedContent);

            var lateContent = new DisposableContent("late-after-close");
            pending.SetResult(new WorkspaceContentResolution(lateContent, WorkspaceContentOwnership.Host));
            DrainDispatcher();

            Assert.True(lateContent.IsDisposed);
            Assert.Equal("Workspace empty", workspace.SelectedContent);
        });
    }

    [Fact]
    public void Resolver_TransferDuringLoadDisposesSourceResultAndResolvesInDestinationHost()
    {
        RunOnStaThread(() =>
        {
            var workspaceManager = new WorkspaceManager();
            var sourceWindow = workspaceManager.CreateWindow("source");
            var destinationWindow = workspaceManager.CreateWindow("destination", activate: false);
            var tab = new WorkspaceTab("moving", "Moving", "screen.moving");
            sourceWindow.TabManager.Add(tab);

            var pending = new TaskCompletionSource<WorkspaceContentResolution>(
                TaskCreationOptions.RunContinuationsAsynchronously);
            var source = new TabbedWorkspaceControl
            {
                ContentResolver = new DelegateResolver((_, _) =>
                    new ValueTask<WorkspaceContentResolution>(pending.Task)),
                Manager = sourceWindow.TabManager
            };
            var destinationContent = new DisposableContent("destination-view");
            var destination = new TabbedWorkspaceControl
            {
                ContentResolver = new DelegateResolver((_, _) =>
                    ValueTask.FromResult(new WorkspaceContentResolution(destinationContent))),
                Manager = destinationWindow.TabManager
            };

            Assert.Equal("Loading…", source.SelectedContent);
            Assert.True(workspaceManager.TransferTab("source", "destination", tab.Id));
            Assert.Same(destinationContent, destination.SelectedContent);
            Assert.Equal("No tab selected.", source.SelectedContent);

            var staleSourceContent = new DisposableContent("stale-source-view");
            pending.SetResult(new WorkspaceContentResolution(
                staleSourceContent, WorkspaceContentOwnership.Host));
            DrainDispatcher();

            Assert.True(staleSourceContent.IsDisposed);
            Assert.Same(destinationContent, destination.SelectedContent);
        });
    }

    [Fact]
    public void EmptyContent_UsesDedicatedTemplateStateAndUpdatesAtRuntime()
    {
        RunOnStaThread(() =>
        {
            var workspace = new TabbedWorkspaceControl { EmptyContent = "Nothing open" };
            Assert.Equal("Nothing open", workspace.SelectedContent);

            workspace.EmptyContent = "Open a tab to begin";
            Assert.Equal("Open a tab to begin", workspace.SelectedContent);

            var manager = new TabManager();
            var tab = new WorkspaceTab("home", "Home", "screen.home");
            manager.Add(tab);
            workspace.Manager = manager;
            Assert.Same(tab.State, workspace.SelectedContent);

            Assert.True(manager.CloseAsync(tab.Id).AsTask().GetAwaiter().GetResult());
            Assert.Equal("Open a tab to begin", workspace.SelectedContent);
        });
    }

    private sealed class DelegateResolver(
        Func<WorkspaceContentRequest, CancellationToken, ValueTask<WorkspaceContentResolution>> resolve)
        : IWorkspaceContentResolver
    {
        public ValueTask<WorkspaceContentResolution> ResolveAsync(
            WorkspaceContentRequest request,
            CancellationToken cancellationToken) => resolve(request, cancellationToken);
    }

    private sealed class DisposableContent(string id) : IDisposable
    {
        public string Id { get; } = id;
        public bool IsDisposed { get; private set; }
        public void Dispose() => IsDisposed = true;
    }

    private static void DrainDispatcher()
    {
        var frame = new DispatcherFrame();
        Dispatcher.CurrentDispatcher.BeginInvoke(
            DispatcherPriority.Background,
            new Action(() => frame.Continue = false));
        Dispatcher.PushFrame(frame);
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
