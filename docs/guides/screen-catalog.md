# Screen Catalog

The Screen Catalog is the application-level registry for screen definitions. It is an additive API in `Tarboosh.UI`; it does not replace the Core tab engine, `ItemsSource`/`ItemAdapter`, or manual workspace composition.

## Registering screens

A parameterless screen can be registered with a strongly typed WPF view:

```csharp
var catalog = new ScreenCatalog();

catalog.RegisterScreen<CompanyInfoView>("company-info", screen =>
{
    screen.Title = "Company Information";
    screen.Icon = ScreenIcon.FromResource("CompanyIcon");
    screen.DuplicatePolicy = DuplicateTabPolicy.ActivateExisting;
});
```

Parameterized registrations preserve the parameter type for title, document identity, state, and view factories:

```csharp
catalog.RegisterScreen<InvoiceParameters, InvoiceView>("sales-invoice", screen =>
{
    screen.ContentKey = "screens.sales-invoice";
    screen.TitleSelector = parameters => $"Invoice #{parameters.InvoiceId}";
    screen.TabKeySelector = parameters => $"sales-invoice:{parameters.InvoiceId}";
    screen.StateFactory = parameters => new InvoiceDocument(parameters.InvoiceId);
    screen.ViewFactory = context => new InvoiceView
    {
        DataContext = context.State
    };
});
```

The default `ViewFactory` creates a new `TView`. Override it when the view needs host-specific construction or binding.

## Identity rules

- `ScreenKey` identifies a registration. Comparisons are ordinal and case-sensitive.
- `ContentKey` identifies the logical content stored on `WorkspaceTab` and in layout persistence.
- If `ContentKey` is omitted, it defaults to the screen key.
- Both screen keys and content keys are unique within one catalog. A duplicate registration throws immediately.
- The catalog stores definitions only. It never stores tabs, document state, or live view instances.
- Whether a screen is parameterless or parameterized is determined by its registration overload/type, not by the runtime parameter value. A typed registration remains parameterized when opened with `null` (or with no argument); it should provide a `TabKeySelector` based on immutable, stable document identity. If no selector is supplied, the open pipeline will use a fresh unique tab identity rather than guessing from mutable parameter values.
- Duplicate-policy precedence is registration override first, then `ActivateExisting` for parameterless singleton screens, then the workspace manager's default for parameterized screens. A parameterized screen without a selector receives a fresh unique tab identity on every open.

## Icons

Use one of the supported shareable descriptions:

- `ScreenIcon.FromImage(imageSource)`
- `ScreenIcon.FromResource(resourceKey)` — preferred for host/theme-specific resources.
- `ScreenIcon.FromTemplate(dataTemplate)`

Do not register a live `UIElement` as an icon. A tab may be shown in different hosts over its lifetime.

## Registration lookup

```csharp
if (catalog.TryGet("company-info", out var registration))
{
    var title = registration!.Title;
}

var invoice = catalog.Get("sales-invoice");
```

`Get` throws `KeyNotFoundException` with the missing key. `TryGet` and `TryGetByContentKey` provide non-throwing lookup.

## Scope of this milestone

This milestone introduces the definition model, identity types, typed/untyped registration builders, icon descriptors, and open-result vocabulary. It does not yet add `OpenScreenAsync`, content-resolver binding, state lifetime tracking, icon rendering in the default tab header, or restore orchestration. Those are subsequent Screen Catalog integration phases; the accepted contract remains in ADR 0012 and the [public API design](../development/screen-catalog-public-api-design.md).
