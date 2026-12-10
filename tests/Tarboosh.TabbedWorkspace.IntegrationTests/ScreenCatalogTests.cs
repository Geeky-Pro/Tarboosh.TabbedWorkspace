using System;
using System.Collections.Generic;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using Tarboosh.TabbedWorkspace;
using Tarboosh.TabbedWorkspace.Models;
using Tarboosh.UI;
using TabbedWorkspaceControl = Tarboosh.UI.Controls.TabbedWorkspace;
using Xunit;

namespace Tarboosh.TabbedWorkspace.IntegrationTests;

public sealed class ScreenCatalogTests
{
    [Fact]
    public void Register_RejectsDuplicateScreenAndContentKeysUsingOrdinalComparison()
    {
        var catalog = new ScreenCatalog();
        catalog.Register(new ScreenRegistration { Key = "home", ViewFactory = _ => new UserControl() });

        var duplicateKey = Assert.Throws<InvalidOperationException>(() =>
            catalog.Register(new ScreenRegistration { Key = "home", ContentKey = "other", ViewFactory = _ => new UserControl() }));
        Assert.Contains("home", duplicateKey.Message);

        var duplicateContentKey = Assert.Throws<InvalidOperationException>(() =>
            catalog.Register(new ScreenRegistration { Key = "other", ContentKey = "home", ViewFactory = _ => new UserControl() }));
        Assert.Contains("home", duplicateContentKey.Message);

        catalog.Register(new ScreenRegistration { Key = "Home", ViewFactory = _ => new UserControl() });
        Assert.Equal(2, catalog.Count);
    }

    [Fact]
    public void OpenScreenAsync_SingletonActivatesExistingWithoutRecreatingStateOrView()
    {
        RunOnStaThread(() =>
        {
            var catalog = new ScreenCatalog();
            var stateCreations = 0;
            var viewCreations = 0;
            catalog.RegisterScreen<UserControl>("home", screen =>
            {
                screen.Title = "Home";
                screen.StateFactory = _ =>
                {
                    stateCreations++;
                    return new object();
                };
                screen.ViewFactory = _ =>
                {
                    viewCreations++;
                    return new UserControl();
                };
            });

            var (workspace, window, control) = CreateHost(catalog);
            var first = control.OpenScreenAsync("home").GetAwaiter().GetResult();
            var state = first.Tab!.State;
            var firstView = control.SelectedContent;

            var second = control.OpenScreenAsync("home").GetAwaiter().GetResult();

            Assert.Equal(ScreenOpenStatus.Opened, first.Status);
            Assert.Equal(ScreenOpenStatus.ActivatedExisting, second.Status);
            Assert.Same(first.Tab, second.Tab);
            Assert.Same(state, second.Tab!.State);
            Assert.Single(window.TabManager.Tabs);
            Assert.Equal(1, stateCreations);
            Assert.Same(firstView, control.SelectedContent);
            Assert.Equal(1, viewCreations);
        });
    }

    [Fact]
    public void RegisterScreen_TypedParametersBuildStableDocumentIdentityAndApplyScreenPolicy()
    {
        RunOnStaThread(() =>
        {
            var catalog = new ScreenCatalog();
            var stateCreations = 0;
            catalog.RegisterScreen<InvoiceParameters, UserControl>("invoice", screen =>
            {
                screen.TitleSelector = p => $"Invoice #{p.Id}";
                screen.TabKeySelector = p => $"invoice:{p.Id}";
                screen.DuplicatePolicy = DuplicateTabPolicy.ActivateExisting;
                screen.StateFactory = p =>
                {
                    stateCreations++;
                    return new InvoiceState(p.Id);
                };
            });

            var (workspace, window, control) = CreateHost(catalog);
            workspace.DuplicatePolicy = DuplicateTabPolicy.RejectDuplicate;

            var first = control.OpenScreenAsync("invoice", new InvoiceParameters(42)).GetAwaiter().GetResult();
            var second = control.OpenScreenAsync("invoice", new InvoiceParameters(42)).GetAwaiter().GetResult();

            Assert.Equal(ScreenOpenStatus.Opened, first.Status);
            Assert.Equal(ScreenOpenStatus.ActivatedExisting, second.Status);
            Assert.Equal("invoice:42", first.Tab!.TabKey);
            Assert.Equal("Invoice #42", first.Tab.Title);
            Assert.Same(first.Tab, second.Tab);
            Assert.IsType<InvoiceState>(first.Tab.State);
            Assert.Equal(1, stateCreations);
            Assert.Single(window.TabManager.Tabs);
        });
    }

    [Fact]
    public void OpenScreenAsync_ParameterizedScreenWithoutSelectorAlwaysCreatesUniqueTabs()
    {
        RunOnStaThread(() =>
        {
            var catalog = new ScreenCatalog();
            catalog.RegisterScreen<InvoiceParameters, UserControl>("invoice", screen =>
            {
                screen.Title = "Invoice";
            });

            var (workspace, window, control) = CreateHost(catalog);
            workspace.DuplicatePolicy = DuplicateTabPolicy.RejectDuplicate;

            var first = control.OpenScreenAsync("invoice", new InvoiceParameters(1)).GetAwaiter().GetResult();
            var second = control.OpenScreenAsync("invoice", new InvoiceParameters(1)).GetAwaiter().GetResult();

            Assert.Equal(ScreenOpenStatus.Opened, first.Status);
            Assert.Equal(ScreenOpenStatus.Opened, second.Status);
            Assert.NotEqual(first.Tab!.TabKey, second.Tab!.TabKey);
            Assert.Equal(2, window.TabManager.Tabs.Count);
        });
    }

    [Fact]
    public void OpenScreenAsync_FactoryFailureReturnsFailedAndLeavesWorkspaceUnchanged()
    {
        RunOnStaThread(() =>
        {
            var catalog = new ScreenCatalog();
            var failure = new InvalidOperationException("state creation failed");
            catalog.Register(new ScreenRegistration
            {
                Key = "broken",
                StateFactory = _ => throw failure,
                ViewFactory = _ => new UserControl()
            });

            var (_, window, control) = CreateHost(catalog);
            var result = control.OpenScreenAsync("broken").GetAwaiter().GetResult();

            Assert.Equal(ScreenOpenStatus.Failed, result.Status);
            Assert.Same(failure, result.Exception);
            Assert.Empty(window.TabManager.Tabs);
        });
    }

    [Fact]
    public void OpenScreenAsync_UnknownKeyThrowsAndCancellationDoesNotCreateTab()
    {
        RunOnStaThread(() =>
        {
            var catalog = new ScreenCatalog();
            catalog.RegisterScreen<UserControl>("home");
            var (_, window, control) = CreateHost(catalog);

            Assert.Throws<KeyNotFoundException>(() =>
                control.OpenScreenAsync("missing").GetAwaiter().GetResult());

            using var cancellation = new CancellationTokenSource();
            cancellation.Cancel();
            var cancelled = control.OpenScreenAsync("home", cancellationToken: cancellation.Token)
                .GetAwaiter().GetResult();

            Assert.Equal(ScreenOpenStatus.Cancelled, cancelled.Status);
            Assert.Empty(window.TabManager.Tabs);
        });
    }

    [Fact]
    public void ScreenIcon_FactoriesCreateShareableIconDefinitions()
    {
        RunOnStaThread(() =>
        {
            Assert.NotNull(ScreenIcon.FromImage(new System.Windows.Media.DrawingImage()));
            Assert.NotNull(ScreenIcon.FromTemplate(new DataTemplate()));
            Assert.NotNull(ScreenIcon.FromResource("HomeIcon"));
        });
    }

    private static (WorkspaceManager Manager, WorkspaceWindow Window, TabbedWorkspaceControl Control) CreateHost(
        ScreenCatalog catalog)
    {
        var manager = new WorkspaceManager();
        var window = manager.CreateWindow("main");
        var control = new TabbedWorkspaceControl
        {
            Manager = window.TabManager,
            WorkspaceManager = manager,
            WorkspaceWindowId = window.Id,
            ScreenCatalog = catalog
        };
        return (manager, window, control);
    }

    private sealed record InvoiceParameters(int Id);
    private sealed record InvoiceState(int Id);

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
