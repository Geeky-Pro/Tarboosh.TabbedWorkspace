# Tarboosh.TabbedWorkspace — Complete Usage Guide

A Chrome-style tabbed workspace library for WPF: tabs in the title bar,
drag to reorder, tear off into floating windows, pinning, safe close with
an unsaved-changes guard, layout restore, light/dark themes with real
Chrome values, and first-class Arabic/RTL support. On top sits the
**Screen Catalog**: register each screen once, open it from anywhere with
one line.

## 1. Installation

The library ships as two packages:

| Package | Contents | Target |
|---|---|---|
| `Tarboosh.TabbedWorkspace` | Core: tab/window state and lifecycle, no WPF | `net10.0` |
| `Tarboosh.UI` | WPF layer: window, tab strip, themes, Screen Catalog | `net10.0-windows` |

```powershell
dotnet add package Tarboosh.UI --prerelease
```

Installing `Tarboosh.UI` pulls in the matching Core package. During
development you can instead add a `ProjectReference` to
`src/Tarboosh.UI/Tarboosh.UI.csproj`. Your application must target
.NET 10 (or newer) on Windows with WPF enabled.

Licensing is dual: GPL-3.0-only for open-source projects, or a commercial
license for proprietary products. See [LICENSE.md](../../LICENSE.md).

## 2. Quick start — a complete tabbed window

Make your main window inherit `TabbedWindow`, put your menu in
`ApplicationHeader` and your status strip in `ApplicationToolbar`, and
register your screens once at startup:

```xml
<ui:TabbedWindow x:Class="MyApp.Shell.MainWindow"
    xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
    xmlns:ui="clr-namespace:Tarboosh.UI;assembly=Tarboosh.UI"
    Title="My App" Width="1180" Height="760"
    FlowDirection="RightToLeft">
    <ui:TabbedWindow.ApplicationHeader>
        <Menu>
            <MenuItem Header="Customers" Click="Customers_Click" />
            <MenuItem Header="New sales invoice" Click="NewInvoice_Click" />
        </Menu>
    </ui:TabbedWindow.ApplicationHeader>
</ui:TabbedWindow>
```

```csharp
using System.Windows;
using Tarboosh.UI;

public partial class MainWindow : TabbedWindow
{
    public MainWindow()
    {
        InitializeComponent();
        ThemeManager.ApplyTheme(Application.Current.Resources, WorkspaceTheme.Light);

        ScreenCatalog = AppScreens.Create(
            openScreen: (key, parameters) => OpenScreenAsync(key, parameters),
            closeTab: async tab => await TabManager.CloseAsync(tab.Id));

        Loaded += async (_, _) => await OpenScreenAsync("dashboard");
    }

    private async void Customers_Click(object sender, RoutedEventArgs e)
        => await OpenScreenAsync("customers");
}
```

Screens are ordinary `UserControl`s — not windows, not pages.

## 3. Screen Catalog — register once, open with one line

```csharp
using Tarboosh.TabbedWorkspace.Models;
using Tarboosh.UI;

public sealed record InvoiceParameters(int InvoiceId);

public static class AppScreens
{
    public static ScreenCatalog Create(
        Func<string, object?, ValueTask<ScreenOpenResult>> openScreen,
        Func<WorkspaceTab, Task> closeTab)
    {
        var catalog = new ScreenCatalog();

        // Singleton screen: opening it twice activates the existing tab.
        catalog.RegisterScreen<CustomersView>("customers", screen =>
        {
            screen.Title = "Customers";
        });

        // Pinned home screen.
        catalog.RegisterScreen<DashboardView>("dashboard", screen =>
        {
            screen.Title = "Home";
            screen.IsPinned = true;
            screen.CanClose = false;
        });

        // Document screen: one tab per invoice number.
        catalog.RegisterScreen<InvoiceParameters, SalesInvoiceView>(
            "sales-invoice", screen =>
        {
            screen.TitleSelector = p => $"Sales invoice #{p.InvoiceId}";
            screen.TabKeySelector = p => $"sales-invoice:{p.InvoiceId}";
            screen.ViewFactory = context =>
                new SalesInvoiceView(context.Parameters.InvoiceId);
        });

        return catalog;
    }
}
```

Open from any button, menu item, or shortcut:

```csharp
await OpenScreenAsync("customers");                                  // singleton
await OpenScreenAsync("sales-invoice", new InvoiceParameters(279));  // document
```

Rules that matter:

- The screen key identifies the registration; the tab key identifies one
  document. Opening invoice 279 twice activates its tab; invoice 280 gets
  its own.
- Parameterless registrations default to `ActivateExisting`. A
  parameterized registration without a `TabKeySelector` opens a fresh tab
  every time.
- Duplicate or unknown keys throw; operational open results are returned
  as `ScreenOpenResult` values.
- One catalog instance is shared by every window of a `WorkspaceManager`;
  floating windows inherit it.
- Document state created by `StateFactory`/`RestoreState` is library-owned
  and released exactly once; parameters you pass directly stay yours.

A button inside a screen opens another screen through the delegate handed
to the view at creation time, so screens never reference the main window:

```csharp
private async void CompanyInfo_Click(object sender, RoutedEventArgs e)
    => await _openScreen!("company-info", null);
```

## 4. Themes and customization

```csharp
ThemeManager.ApplyTheme(Application.Current.Resources, WorkspaceTheme.Light);
ThemeManager.ApplyTheme(Application.Current.Resources, WorkspaceTheme.Dark);
ThemeManager.ApplyTheme(Application.Current.Resources, WorkspaceTheme.System);
LocalizationManager.ApplyLanguage(Application.Current.Resources, WorkspaceLanguage.Arabic);
```

The palettes use real Chrome values (dark strip `#202124`, active tab
`#35363A`, text `#E8EAED`; light strip `#DEE1E6`, active tab white). Every
color and metric is a `Workspace.*` resource you can override after
`ApplyTheme`:

```csharp
var resources = Application.Current.Resources;
resources["Workspace.TabActive"] = new SolidColorBrush(Color.FromRgb(0xC1, 0x3E, 0x04));
resources["Workspace.TabActiveForeground"] = Brushes.White;
resources["Workspace.CaptionHeight"] = 40d;
resources["Workspace.WindowButtonWidth"] = 46d;
resources["Workspace.TabCloseButtonSize"] = 22d;
resources["Workspace.TabHeaderPadding"] = new Thickness(12, 7, 12, 7);
```

Context menus (right-click a tab, or the all-tabs menu) follow the theme
in both modes.

## 5. Tab and window behavior

- **Drag to reorder** inside the strip, with an insertion indicator.
- **Tear-off:** drag a tab out to create a floating window that inherits
  the source size and flow direction (RTL stays RTL); drag it back to
  merge.
- **Pinning:** pinned tabs show a pin icon and cannot be closed
  individually; closing the window closes them with the rest after the
  unsaved-changes guard. Explicit Close All keeps pinned tabs,
  browser-style.
- **Unsaved-changes guard:** set `HasUnsavedChanges` on the tab and
  `ConfirmUnsavedChangesAsync` on the window; refusing keeps everything
  as it was.
- **Recently closed:** reopening restores the tab with its state, without
  re-running factories.
- **Layout persistence:** versioned JSON restores windows, tabs, and the
  active tab, with atomic save and backup recovery.
- **Ownership:** one `WorkspaceManager` owns one primary window plus its
  floating windows; multiple primary windows mean separate managers.

## 6. Embedding in an existing window

If you already have your own window, embed the `TabbedWorkspace` control
and bind it to your MVVM collection through an item adapter; see the
[embedding guide](embedding-tabbed-workspace.md). Window chrome buttons
hide automatically outside `TabbedWindow`.

## 7. Samples

- `samples/TabbedWorkspace.ConsumerSample` — realistic MVVM + Screen
  Catalog consumption, Arabic menu, sun/moon theme toggle.
- `src/Tarboosh.TabbedWorkspace.Demo` — the lower-level engine directly.
- `samples/TabbedWorkspace.PackageConsumerSample` — NuGet package
  consumption smoke test.

## 8. Known limitations and roadmap

- The new-tab (+) button does not yet work in floating windows.
- Closing a floating window returns its tabs to the main window instead
  of closing them.
- `ApplicationHeader` appears in the main window only; floating windows
  carry the tab strip only.
- Smooth tab open/close animations, many-tabs overflow behavior, and
  mixed-DPI validation are in progress.
