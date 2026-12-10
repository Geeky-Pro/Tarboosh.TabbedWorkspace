# Tarboosh.TabbedWorkspace

A reusable browser-style tabbed workspace engine and WPF control library for .NET 10 applications.

**Current status:** productization preview. Core tab lifecycle, embeddable WPF control, floating-window workflows, consumer-owned MVVM collection adapters, content resolution, themes/localization, workspace persistence, and the initial UI Automation contract are implemented. Preview NuGet packages are built by CI but are not published to NuGet.org.

## Product scope

- Horizontal browser-style tabs; vertical tabs, docking panels, and split layouts are out of scope.
- Embeddable `TabbedWorkspace` WPF control plus an optional `TabbedWindow` top-level façade.
- Consumer-owned `ItemsSource` collections with adapter-based MVVM integration.
- Logical tab identity, pinning, close guards, recently closed history, and configurable active-tab fallback.
- Drag reorder, tear-off, reattach, and cross-window tab transfer without moving WPF visuals between hosts.
- Async content resolution with cancellation, stale-result protection, explicit ownership, and per-host cache policy.
- Light/Dark/System/High Contrast/Custom themes, stable DynamicResource tokens, and English/Arabic UI strings.
- Versioned JSON layout persistence with atomic save, backup recovery, debounced autosave, and monitor-aware WPF placement tracking.
- Initial UI Automation roles and activation patterns for the tab strip and tab headers.
- RTL-aware layout and pointer behavior.

## Architecture

The solution separates logical workspace state from WPF presentation:

| Project | Target | Responsibility |
|---|---|---|
| `Tarboosh.TabbedWorkspace` | `net10.0` | WPF-independent tab/window state, lifecycle, duplicate policies, and layout persistence |
| `Tarboosh.UI` | `net10.0-windows` | WPF controls, templates, floating-window hosts, themes, localization, and UI Automation |
| `Tarboosh.TabbedWorkspace.Demo` | Windows WPF | Engine and floating-window demonstration |
| `TabbedWorkspace.ConsumerSample` | Windows WPF | Standalone consumer-style MVVM sample |
| `Tarboosh.TabbedWorkspace.Tests` | `net10.0` | Core unit tests |
| `Tarboosh.TabbedWorkspace.IntegrationTests` | `net10.0-windows` | STA WPF integration tests |

Key architectural rules:

1. Core must not reference WPF types.
2. Cross-window operations transfer logical tab state; each destination host resolves its own view.
3. WPF visuals are never reparented between windows.
4. `WorkspaceTab.Id` identifies a tab instance; `TabKey` identifies its logical destination.
5. Persist workspace layout only. Never serialize `WorkspaceTab.State`, business records, credentials, or live WPF visuals.

## NuGet packages

The preview package identities are:

- `Tarboosh.TabbedWorkspace` — framework-independent Core.
- `Tarboosh.UI` — WPF controls; depends on the matching Core package.

Current preview version: `0.1.0-preview.1`.

The [NuGet package validation workflow](.github/workflows/package-validation.yml) restores, builds, tests, packs both projects, and uploads the resulting `.nupkg`/`.snupkg` artifacts to the GitHub Actions run. It does **not** publish packages to NuGet.org. It also restores and builds `samples/TabbedWorkspace.PackageConsumerSample` against a temporary local feed containing the freshly packed packages.

## Screen Catalog

Application-style consumers can register screens once and open them with one call. The catalog keeps definitions separate from open tab state and composes with the existing content resolver. See the [Screen Catalog guide](docs/guides/embedding-tabbed-workspace.md#screen-catalog--one-call-screen-opening) for typed registrations, document identity, duplicate-policy precedence, icons, and host integration.

```csharp
var catalog = new ScreenCatalog();
catalog.RegisterScreen<InvoiceParameters, InvoiceView>("sales-invoice", screen =>
{
    screen.TitleSelector = p => $"Invoice #{p.InvoiceId}";
    screen.TabKeySelector = p => $"sales-invoice:{p.InvoiceId}";
    screen.StateFactory = p => new InvoiceDocument(p.InvoiceId);
});

var window = new TabbedWindow { ScreenCatalog = catalog };
var result = await window.OpenScreenAsync("sales-invoice", new InvoiceParameters(279));
```

## Quick start

The current consumer sample uses project references while the preview packages are validated:

```powershell
dotnet run --project samples/TabbedWorkspace.ConsumerSample/TabbedWorkspace.ConsumerSample.csproj
```

A minimal WPF host embeds the public control:

```xml
<ui:TabbedWorkspace
    Manager="{Binding TabManager}"
    ItemAdapter="{Binding TabItemAdapter}"
    ItemsSource="{Binding OpenTabs}"
    SelectedItem="{Binding ActiveItem, Mode=TwoWay}"
    SelectedTab="{Binding ActiveTab, Mode=TwoWay}"
    ItemTemplate="{StaticResource DocumentHeaderTemplate}"
    ActiveContentTemplate="{StaticResource DocumentContentTemplate}" />
```

For a ready-made top-level host, use `TabbedWindow`; omit `WorkspaceManager` to create a self-contained workspace, or inject one to place the window in an existing logical workspace:

```xml
<ui:TabbedWindow
    ItemAdapter="{Binding TabItemAdapter}"
    ItemsSource="{Binding OpenTabs}"
    SelectedItem="{Binding ActiveItem, Mode=TwoWay}"
    SelectedTab="{Binding ActiveTab, Mode=TwoWay}"
    ActiveContentTemplate="{StaticResource DocumentContentTemplate}" />
```

The host owns its `ObservableCollection<T>`;

See [the embedding guide]

## Core lifecycle example

```csharp
var workspace = new WorkspaceManager
{
    DuplicatePolicy = DuplicateTabPolicy.ActivateExisting
};

var main = workspace.CreateWindow("main");
var tab = new WorkspaceTab(
    id: Guid.NewGuid().ToString("N"),
    title: "Customer 42",
    contentKey: "customers.details",
    state: customerViewModel,
    tabKey: "customer:42");

var result = workspace.OpenTab(main.Id, tab);
```

Duplicate policies are `AllowMultiple`, `ActivateExisting`, and `RejectDuplicate`. Direct `TabManager.Add` remains a local Core operation; use `WorkspaceManager.OpenTab` when workspace-wide duplicate handling is required.

Multi-tab shutdown uses a two-phase close process:

```csharp
await workspace.CloseAllWindowsAsync(ConfirmUnsavedChangesAsync);
```

## Theme and localization

Apply theme and language independently during application startup:

```csharp
ThemeManager.ApplyTheme(Application.Current.Resources, WorkspaceTheme.System);
LocalizationManager.ApplyLanguage(Application.Current.Resources, WorkspaceLanguage.Arabic);
```

Consumer-specific resource overrides can be layered with `ThemeManager.ApplyCustomTheme`. The host controls `FlowDirection` separately from language selection.

## Layout persistence

```csharp
await using var autoSave = new WorkspaceLayoutAutoSave(
    workspace,
    "workspace-layout.json",
    TimeSpan.FromMilliseconds(500));

// Before an orderly application shutdown:
await autoSave.FlushAsync();
```

The JSON layout stores logical window/tab metadata and optional window placement. A tab factory can rehydrate application-owned state when restoring. The file store uses a temporary file and backup copy, and can recover from a valid `.bak` when the primary layout is invalid.

## Build and test

Requirements:
- .NET 10 SDK
- Windows for building/running WPF applications and integration tests
- Visual Studio 2026 or a compatible .NET 10 development environment

From the repository root:

```powershell
dotnet restore Tarboosh.TabbedWorkspace.sln
dotnet build Tarboosh.TabbedWorkspace.sln --configuration Release
dotnet test Tarboosh.TabbedWorkspace.sln --configuration Release
```

Run the demo:

```powershell
dotnet run --project src/Tarboosh.TabbedWorkspace.Demo
```

Run the consumer sample:

```powershell
dotnet run --project samples/TabbedWorkspace.ConsumerSample/TabbedWorkspace.ConsumerSample.csproj
```

`TabbedWorkspace.PackageConsumerSample` is a separate package-reference smoke test. It is intentionally not included in the solution because it restores preview packages from the temporary local feed produced by the package-validation workflow.

## Remaining before a stable release

- Finalize the remaining public command surface and optional `TabbedWindow` facade.
- Complete selection-item UI Automation semantics, keyboard-only accessibility review, and screen-reader testing.
- Add schema migrations and missing-content resolver placeholders for restored layouts.
- Validate mixed-DPI/multi-monitor behavior and performance on large workspaces.
- Complete API compatibility review, package metadata verification, and a signed/tagged release process.

Vertical tabs, IDE-style docking panels, and split-pane layouts remain intentionally out of scope.

## Repository guidance

- [AGENTS.md](AGENTS.md) — engineering rules for contributors and coding agents.
- [.agents/PROJECT_CONTEXT.md](.agents/PROJECT_CONTEXT.md) — product and architecture context.
- [.agents/CURRENT_STATE.md](.agents/CURRENT_STATE.md) — verified implementation state.
- [.agents/CHANGELOG.md](.agents/CHANGELOG.md) and [.agents/DECISIONS.md](.agents/DECISIONS.md).
- [docs/](docs/) — product requirements, architecture decisions, guides, and roadmap.
