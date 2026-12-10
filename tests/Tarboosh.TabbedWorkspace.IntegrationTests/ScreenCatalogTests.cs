using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Windows.Media;
using Tarboosh.TabbedWorkspace.Models;
using Tarboosh.UI;
using Xunit;

namespace Tarboosh.TabbedWorkspace.IntegrationTests;

public sealed class ScreenCatalogTests
{
    [Fact]
    public void Register_UsesScreenKeyAsDefaultContentKey_AndDoesNotCreateAView()
    {
        RunOnStaThread(() =>
        {
            var created = 0;
            var catalog = new ScreenCatalog();
            var registration = new ScreenRegistration("company-info", _ =>
            {
                created++;
                return new TestView();
            })
            {
                Title = "Company information"
            };

            catalog.Register(registration);

            Assert.Equal(1, catalog.Count);
            Assert.Equal("company-info", registration.Key.Value);
            Assert.Equal("company-info", registration.ContentKey.Value);
            Assert.Equal("Company information", catalog.Get("company-info").Title);
            Assert.Equal(0, created);
        });
    }

    [Fact]
    public void Register_RejectsDuplicateScreenKeysUsingOrdinalComparison()
    {
        RunOnStaThread(() =>
        {
            var catalog = new ScreenCatalog();
            catalog.Register(CreateRegistration("Orders", "content.orders"));

            var exception = Assert.Throws<InvalidOperationException>(() =>
                catalog.Register(CreateRegistration("Orders", "content.orders.second")));

            Assert.Contains("Orders", exception.Message);
            Assert.True(catalog.Contains("Orders"));
            Assert.False(catalog.Contains("orders"));
            Assert.Equal(1, catalog.Count);
        });
    }

    [Fact]
    public void Register_RejectsDuplicateContentKeysAcrossDifferentScreens()
    {
        RunOnStaThread(() =>
        {
            var catalog = new ScreenCatalog();
            catalog.Register(CreateRegistration("orders.list", "shared.orders"));

            var exception = Assert.Throws<InvalidOperationException>(() =>
                catalog.Register(CreateRegistration("orders.search", "shared.orders")));

            Assert.Contains("shared.orders", exception.Message);
            Assert.Equal(1, catalog.Count);
        });
    }

    [Fact]
    public void RegisterScreen_UsesTypedSelectorsFactoriesAndViewContext()
    {
        RunOnStaThread(() =>
        {
            var catalog = new ScreenCatalog();
            catalog.RegisterScreen<int, TestView>("invoice", screen =>
            {
                screen.TitleSelector = id => $"Invoice #{id}";
                screen.TabKeySelector = id => $"invoice:{id}";
                screen.StateFactory = id => new InvoiceState(id);
                screen.DuplicatePolicy = Tarboosh.TabbedWorkspace.DuplicateTabPolicy.ActivateExisting;
                screen.IsPinned = true;
                screen.ViewFactory = context =>
                {
                    Assert.Equal(42, context.Parameters);
                    Assert.IsType<InvoiceState>(context.State);
                    return new TestView();
                };
            });

            var registration = catalog.Get("invoice");
            Assert.Equal("Invoice #42", registration.TitleSelector!(42));
            Assert.Equal("invoice:42", registration.TabKeySelector!(42));
            Assert.Equal(new InvoiceState(42), registration.StateFactory!(42));
            Assert.Equal(typeof(int), registration.ParametersType);
            Assert.Equal(Tarboosh.TabbedWorkspace.DuplicateTabPolicy.ActivateExisting, registration.DuplicatePolicy);
            Assert.True(registration.IsPinned);

            var tab = new WorkspaceTab("invoice-42", "Invoice #42", registration.ContentKey.Value,
                state: new InvoiceState(42), tabKey: "invoice:42");
            var view = registration.ViewFactory(new ScreenContentContext(
                tab, 42, tab.State, "primary", Dispatcher.CurrentDispatcher));

            Assert.IsType<TestView>(view);
        });
    }

    [Fact]
    public void RegisterScreen_ParameterlessRegistrationDefaultsToFreshViewFactory()
    {
        RunOnStaThread(() =>
        {
            var catalog = new ScreenCatalog();
            catalog.RegisterScreen<TestView>("home", screen =>
            {
                screen.Title = "Home";
                screen.Icon = ScreenIcon.FromResource("HomeIcon");
            });

            var registration = catalog.Get("home");
            var tab = new WorkspaceTab("home-tab", "Home", registration.ContentKey.Value);
            var view = registration.ViewFactory(new ScreenContentContext(
                tab, null, null, "primary", Dispatcher.CurrentDispatcher));

            Assert.IsType<TestView>(view);
            Assert.IsType<ScreenIcon.ResourceScreenIcon>(registration.Icon);
        });
    }

    [Fact]
    public void DuplicatePolicy_UsesRegistrationThenSingletonDefaultThenWorkspaceDefault()
    {
        RunOnStaThread(() =>
        {
            var catalog = new ScreenCatalog();
            catalog.RegisterScreen<TestView>("singleton", screen => screen.Title = "Singleton");
            catalog.RegisterScreen<int, TestView>("document", screen =>
            {
                screen.TitleSelector = id => $"Document {id}";
                screen.TabKeySelector = id => $"document:{id}";
            });
            catalog.RegisterScreen<TestView>("forced", screen =>
            {
                screen.Title = "Forced";
                screen.DuplicatePolicy = Tarboosh.TabbedWorkspace.DuplicateTabPolicy.RejectDuplicate;
            });
            catalog.RegisterScreen<int, TestView>("unkeyed", screen =>
                screen.TitleSelector = id => $"Unkeyed {id}");

            Assert.Equal(
                Tarboosh.TabbedWorkspace.DuplicateTabPolicy.ActivateExisting,
                catalog.Get("singleton").ResolveDuplicatePolicy(null, Tarboosh.TabbedWorkspace.DuplicateTabPolicy.RejectDuplicate));
            Assert.Equal(
                Tarboosh.TabbedWorkspace.DuplicateTabPolicy.RejectDuplicate,
                catalog.Get("forced").ResolveDuplicatePolicy(null, Tarboosh.TabbedWorkspace.DuplicateTabPolicy.AllowMultiple));
            Assert.Equal(
                Tarboosh.TabbedWorkspace.DuplicateTabPolicy.RejectDuplicate,
                catalog.Get("document").ResolveDuplicatePolicy(42, Tarboosh.TabbedWorkspace.DuplicateTabPolicy.RejectDuplicate));
            Assert.NotEqual(
                catalog.Get("unkeyed").GetTabKey(42, "fresh-one"),
                catalog.Get("unkeyed").GetTabKey(42, "fresh-two"));
        });
    }

    [Fact]
    public void TypedRegistration_RemainsParameterizedWhenParametersAreNull()
    {
        RunOnStaThread(() =>
        {
            var catalog = new ScreenCatalog();
            catalog.RegisterScreen<string?, TestView>("typed-null", screen =>
            {
                screen.Title = "Typed nullable screen";
                screen.TabKeySelector = parameters =>
                    parameters is null ? "typed-null:default" : $"typed-null:{parameters}";
            });
            catalog.RegisterScreen<string?, TestView>("typed-unkeyed", screen =>
                screen.Title = "Typed unkeyed screen");
            catalog.RegisterScreen<TestView>("parameterless", screen =>
                screen.Title = "Parameterless screen");

            var typed = catalog.Get("typed-null");
            var typedUnkeyed = catalog.Get("typed-unkeyed");
            var parameterless = catalog.Get("parameterless");

            Assert.Equal(typeof(string), typed.ParametersType);
            Assert.Equal("typed-null:default", typed.GetTabKey(null, "fresh-one"));
            Assert.Equal(
                Tarboosh.TabbedWorkspace.DuplicateTabPolicy.RejectDuplicate,
                typed.ResolveDuplicatePolicy(null, Tarboosh.TabbedWorkspace.DuplicateTabPolicy.RejectDuplicate));

            Assert.NotEqual(
                typedUnkeyed.GetTabKey(null, "fresh-one"),
                typedUnkeyed.GetTabKey(null, "fresh-two"));
            Assert.Equal(
                Tarboosh.TabbedWorkspace.DuplicateTabPolicy.RejectDuplicate,
                typedUnkeyed.ResolveDuplicatePolicy(null, Tarboosh.TabbedWorkspace.DuplicateTabPolicy.RejectDuplicate));

            Assert.Equal("parameterless", parameterless.GetTabKey(null, "unused"));
            Assert.Equal(
                Tarboosh.TabbedWorkspace.DuplicateTabPolicy.ActivateExisting,
                parameterless.ResolveDuplicatePolicy(null, Tarboosh.TabbedWorkspace.DuplicateTabPolicy.RejectDuplicate));
        });
    }

    [Fact]
    public void ScreenIcon_FromImageClonesAndFreezesShareableSource()
    {
        RunOnStaThread(() =>
        {
            var source = new DrawingImage(new GeometryDrawing(
                Brushes.Black, null, new RectangleGeometry(new Rect(0, 0, 16, 16))));

            var icon = Assert.IsType<ScreenIcon.ImageScreenIcon>(ScreenIcon.FromImage(source));

            Assert.NotSame(source, icon.Source);
            Assert.True(icon.Source.IsFrozen);
            Assert.False(source.IsFrozen);
        });
    }

    [Fact]
    public void Register_RequiresStaticOrDynamicTitle()
    {
        RunOnStaThread(() =>
        {
            var catalog = new ScreenCatalog();

            var exception = Assert.Throws<ArgumentException>(() =>
                catalog.Register(new ScreenRegistration("untitled", _ => new TestView())));

            Assert.Contains("Title", exception.Message);
            Assert.Empty(catalog.Registrations);
        });
    }

    [Fact]
    public void Lookup_SupportsScreenKeyAndContentKeyValueTypes()
    {
        RunOnStaThread(() =>
        {
            var catalog = new ScreenCatalog();
            catalog.Register(CreateRegistration("sales.invoice", "content.invoice"));

            Assert.Same(catalog.Get("sales.invoice"), catalog.Get(new ScreenKey("sales.invoice")));
            Assert.True(catalog.TryGetByContentKey(new ContentKey("content.invoice"), out var found));
            Assert.Equal("sales.invoice", found!.Key.Value);
        });
    }

    [Fact]
    public void Lookup_UnknownScreenNamesTheMissingKey()
    {
        var catalog = new ScreenCatalog();

        var exception = Assert.Throws<KeyNotFoundException>(() => catalog.Get("missing.screen"));

        Assert.Contains("missing.screen", exception.Message);
        Assert.False(catalog.TryGet("missing.screen", out _));
    }

    [Fact]
    public void ScreenKeyAndContentKey_RejectBlankValues()
    {
        Assert.Throws<ArgumentException>(() => new ScreenKey(" "));
        Assert.Throws<ArgumentException>(() => new ContentKey(""));
        Assert.Equal("screen.orders", new ScreenKey("screen.orders").Value);
    }

    private static ScreenRegistration CreateRegistration(string key, string contentKey) =>
        new(key, _ => new TestView(), contentKey) { Title = key };

    private sealed class TestView : UserControl { public TestView() { } }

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
