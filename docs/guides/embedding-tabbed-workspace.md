# Embedding TabbedWorkspace

The primary WPF entry point is `TabbedWorkspace`, an embeddable control for an existing application `Window`. It does not impose a custom or chromeless window frame by default. Hosts using `ChromelessWindow` can opt into integrated minimize/maximize/close commands in the browser tab caption row with `ShowWindowChromeControls="True"`.

## Optional top-level window façade

`TabbedWindow` composes the same public `TabbedWorkspace` control and provides a ready-made chromeless host. It is defined in C# (rather than XAML) so consuming applications can use it as the root of their own XAML window. Its default constructor creates a `WorkspaceManager`, one primary logical `WorkspaceWindow`, and a `FloatingWindowManager`; tear-off hosts are also `TabbedWindow` instances and receive newly resolved host content rather than reparented visuals.

```xml
<ui:TabbedWindow
    xmlns:ui="clr-namespace:Tarboosh.UI;assembly=Tarboosh.UI"
    ItemAdapter="{Binding TabItemAdapter}"
    ItemsSource="{Binding OpenTabs}"
    SelectedItem="{Binding ActiveItem, Mode=TwoWay}"
    SelectedTab="{Binding ActiveTab, Mode=TwoWay}"
    ItemTemplate="{StaticResource WorkspaceTabHeaderTemplate}"
    ActiveContentTemplate="{StaticResource WorkspaceContentTemplate}"
    ConfirmUnsavedChangesAsync="{Binding ConfirmCloseAsync}" />
```

Inject a `WorkspaceManager` through the constructor or the bindable `WorkspaceManager` property when the host belongs to an application-managed logical workspace. The façade creates a new primary logical window in that manager. The manager should represent the full workspace scope for this top-level host: closing the façade calls `CloseAllWindowsAsync` with the configured close guard, and a declined guard leaves tabs and floating hosts unchanged. `Workspace`, `WorkspaceWindow`, `TabManager`, and `FloatingWindowManager` are exposed for host-specific operations. Replace the manager only while this host has no tabs or floating windows.

Closing the façade is a workspace-shutdown operation: every tab is included even when `CanClose=false`. The configured unsaved-change guard is still invoked for every dirty tab, including pinned/non-closable tabs; declining any prompt keeps the window and workspace intact.

By contrast, the explicit `CloseAllTabsAsync` command uses browser-style behavior and leaves tabs with `CanClose=false` open. `CanClose` hides/disables individual tab-close affordances and blocks individual close requests; it does not prevent the host window or workspace from shutting down.

The façade forwards the common ItemsSource, adapter, selection, template, resolver, close-guard, command, tear-off, and keyboard-shortcut properties. It also exposes `ApplicationHeader`, `ApplicationHeaderTemplate`, `ApplicationToolbar`, and `ApplicationToolbarTemplate`. These regions are application-owned and render below the TabStrip, before active workspace content. The Header Menu and toolbar are not duplicated in floating hosts unless the host explicitly supplies them.

```text
TabStrip
ApplicationHeader
ApplicationToolbar (optional)
Active Workspace Content
```

Existing application shells can continue to use `TabbedWorkspace` directly and supply their own shared floating-window coordinator.

### Floating-window presentation inheritance

When a tab is torn off from a registered WPF host, the floating host inherits the source window's `FlowDirection` and rendered `ActualWidth`/`ActualHeight`. Each size dimension is inherited only when the floating-window factory leaves that dimension unset (`double.NaN`) and the source reports a positive measured `ActualWidth` or `ActualHeight`; an unmeasured dimension is left untouched. An explicit factory `Width` or `Height` is preserved independently. Inherited dimensions are capped to the work area of the monitor at the requested tear-off position, or the source window's monitor when no position is supplied, with monitor DPI accounted for.

The source window's `Title`, `MinWidth`, and `MinHeight` are intentionally not copied. A floating host may represent a different document/window identity, so its title remains under the host/factory's control. Minimum dimensions are also host-specific constraints; copying them could force a detached window larger than the available work area. Reattaching a tab does not modify the primary host's direction or sizing.

### Empty workspace, loading, and error presentation

The control exposes separate presentation states so an application can customize each case without replacing the content host:

- `EmptyContent` / `EmptyContentTemplate`: no active tab is selected.
- `LoadingContent` / `LoadingContentTemplate`: an asynchronous resolver is running.
- `ErrorContent` / `ErrorContentTemplate`: content resolution failed; inspect `ContentResolutionFailed` for diagnostics.

These properties can be updated at runtime. The default empty state displays “No tab selected.”

## Bind a consumer-owned collection

Use a mutable `ObservableCollection<T>` and an item adapter to map application view models to Core `WorkspaceTab` descriptors.

```xml
<Window
    ...
    xmlns:controls="clr-namespace:Tarboosh.UI.Controls;assembly=Tarboosh.UI">
    <controls:TabbedWorkspace
        x:Name="Workspace"
        ShowWindowChromeControls="True"
        Manager="{Binding TabManager}"
        ItemAdapter="{Binding TabItemAdapter}"
        ItemsSource="{Binding OpenTabs}"
        SelectedItem="{Binding ActiveItem, Mode=TwoWay}"
        SelectedTab="{Binding ActiveTab, Mode=TwoWay}"
        ActiveContentTemplate="{StaticResource WorkspaceContentTemplate}"
        ItemTemplate="{StaticResource WorkspaceTabHeaderTemplate}"
        ConfirmUnsavedChangesAsync="{Binding ConfirmCloseAsync}" />
</Window>
```

`ItemsSource` must implement both mutable non-generic `IList` and `INotifyCollectionChanged`; `ObservableCollection<T>` is supported. The library keeps the consumer's collection instance and does not dispose it. It does update that collection when workspace UI actions close or reorder tabs, so the application and tab manager remain synchronized. Mutate the collection and mapped item properties on the WPF host's owning Dispatcher; marshal background updates to that Dispatcher before raising collection or property-change notifications.

## Map application view models

Implement `IWorkspaceTabItemAdapter`, or use `DelegateWorkspaceTabItemAdapter<TItem>` to avoid a custom adapter class:

```csharp
using System.Collections.ObjectModel;
using Tarboosh.TabbedWorkspace;
using Tarboosh.TabbedWorkspace.Models;
using Tarboosh.UI.Adapters;

public sealed class ShellViewModel
{
    public TabManager TabManager { get; } = new();
    public ObservableCollection<ScreenTabItem> OpenTabs { get; } = [];

    public IWorkspaceTabItemAdapter TabItemAdapter { get; } =
        new DelegateWorkspaceTabItemAdapter<ScreenTabItem>(
            item => new WorkspaceTab(
                id: item.Id,
                title: item.Title,
                contentKey: item.ContentKey,
                state: item),
            tab => (ScreenTabItem)tab.State!,
            (item, tab, propertyName) =>
            {
                if (propertyName == nameof(ScreenTabItem.Title))
                    tab.Rename(item.Title);
            });
}
```

The adapter contract is:

- `CreateTab(item)`: create a logical tab descriptor for a consumer item. Tab IDs must be unique within the manager.
- `GetItem(tab)`: return the stable consumer item represented by a logical tab. The item is commonly retained in `WorkspaceTab.State`.
- `UpdateTab(item, tab, propertyName)`: optional callback invoked when the consumer item raises `INotifyPropertyChanged`; update tab metadata such as its title or other adapter-controlled fields.

The adapter must not create or retain WPF visual objects. The active content template receives `WorkspaceTab.State`, so the host can present the original view model.

## Collection synchronization rules

The bridge synchronizes collection `Add`, `Remove`, `Move`, `Replace`, and `Reset` changes with the existing Core `TabManager`. Tab operations initiated through the manager or workspace UI are reflected back into the consumer collection.

- The consumer owns the collection instance and may mutate it; the library never replaces or disposes it.
- Items cannot be null. The adapter must produce unique tab IDs for distinct open tab instances.
- Pinned items must precede unpinned items in the collection, matching Core ordering rules.
- An external collection removal is rejected and the item restored if its tab is non-closable or has unsaved changes.
- Use `CloseTabAsync` (or `TabManager.CloseAsync`) to run the asynchronous close guard before removing a dirty item.
- Synchronization callback failures are reported through `ItemsSourceSynchronizationFailed`.

Example host-initiated guarded close:

```csharp
var closed = await Workspace.CloseTabAsync(
    tabId,
    cancellationToken);
```

The `ConfirmUnsavedChangesAsync` callback is used by the embedded tab strip and by `CloseTabAsync`. A successful close removes the corresponding item from `OpenTabs`; a declined/cancelled close leaves both the manager and collection unchanged.

## Imperative Core usage

For simple hosts whose collection already contains `WorkspaceTab` objects, omit `ItemAdapter`; the default adapter maps each item to itself. You can also omit `ItemsSource` and populate `Manager` directly.

## Selection and content

- `Manager`: Core `TabManager`, the logical source of truth.
- `SelectedItem`: two-way dependency property containing the consumer item mapped from the active tab by `ItemAdapter` (the default adapter returns the `WorkspaceTab`).
- `SelectedTab`: two-way dependency property containing the active logical `WorkspaceTab`.
- `SelectedIndex`: two-way dependency property containing the active tab's zero-based index.
- Set `SelectedItem` or `SelectedTab` to `null`, or `SelectedIndex` to `-1`, to clear active selection while keeping all tabs open; the control shows its empty-workspace presentation.
- `SelectedContent`: read-only dependency property containing the active tab's `State`.
- `ItemTemplate` / `ItemTemplateSelector`: customizable content inside each built-in tab header.
- `ItemContainerStyle`: style applied to each `TabHeader` container.
- `ActiveContentTemplate` / `ActiveContentTemplateSelector`: presentation of the active state object.
- `ConfirmUnsavedChangesAsync`: host callback for dirty-tab close confirmation.
- `CloseTabAsync`: public asynchronous close entry point.
- `ItemsSourceSynchronizationFailed`: reports collection/adapter synchronization failures.

The control composes the existing `TabStrip`; it does not duplicate Core lifecycle behavior. Cross-window transfer continues to move logical tab state only; the destination host resolves its own WPF view.

## Logical tab identity and duplicate policy

`WorkspaceTab.Id` identifies one open tab instance. `WorkspaceTab.TabKey` identifies the logical screen or document and defaults to `Id`. Supply the same TabKey for different tab instances that represent the same logical destination:

```csharp
var tab = new WorkspaceTab(
    id: Guid.NewGuid().ToString("N"),
    title: "Customer 42",
    contentKey: "customers.details",
    state: customerViewModel,
    tabKey: "customer:42");
```

Use `WorkspaceManager.OpenTab` when the application needs workspace-wide duplicate handling:

```csharp
var workspace = new WorkspaceManager
{
    DuplicatePolicy = DuplicateTabPolicy.ActivateExisting
};

var result = workspace.OpenTab(mainWindow.Id, tab);
switch (result.Status)
{
    case WorkspaceTabOpenStatus.Added:
        // A new tab instance was created.
        break;
    case WorkspaceTabOpenStatus.ActivatedExisting:
        // result.Tab and result.Window identify the existing tab.
        break;
    case WorkspaceTabOpenStatus.Rejected:
        // A duplicate key was rejected.
        break;
}
```

The policies are `AllowMultiple` (default), `ActivateExisting`, and `RejectDuplicate`. Direct `TabManager.Add` is intentionally a local Core operation and does not search other windows for duplicate keys. Transfers into a destination with a duplicate key are rejected under restrictive policies; `ActivateExisting` activates the destination match instead.

For screens that create state only when a new tab is actually needed, use the factory overload. The duplicate decision, factory call, and add run synchronously as one non-interleaved workspace operation:

```csharp
var result = workspace.OpenTab(
    mainWindow.Id,
    tabKey: "invoice:42",
    tabFactory: () => new WorkspaceTab(
        id: Guid.NewGuid().ToString("N"),
        title: "Invoice 42",
        contentKey: "invoices.details",
        state: CreateInvoiceDocument(42),
        tabKey: "invoice:42"),
    policyOverride: DuplicateTabPolicy.ActivateExisting);

if (result.Status == WorkspaceTabOpenStatus.Rejected)
{
    // result.Window and result.Tab identify the existing duplicate.
}
```

The factory is never called for `ActivatedExisting` or `Rejected`, and is called at most once for an add. A thrown factory or a returned tab whose `TabKey` does not match the requested key leaves the workspace unchanged. The optional per-call policy overrides `WorkspaceManager.DuplicatePolicy` without changing the manager-wide default. Factories must be synchronous, fast, and must not re-enter the same `WorkspaceManager`.

## MVVM commands

The public control accepts optional `ICommand` properties:
- `NewTabCommand` — invoked by the new-tab button and Ctrl+T.
- `ReopenLastClosedCommand` — invoked by the overflow menu and Ctrl+Shift+T.
- `CloseAllTabsCommand` — invoked by the overflow menu's close-all action.

Each command receives the current `TabManager` as its command parameter. When a command is not supplied, the control preserves its built-in behavior: `NewTabRequested` is raised for new tabs, and the built-in Core reopen/guarded close-all operations are used.

The host can also call `TabbedWorkspace.CloseTabAsync` and `TabbedWorkspace.CloseAllTabsAsync` directly. Both operations use the configured `ConfirmUnsavedChangesAsync` guard.

## Workspace lifecycle events

Subscribe once to the workspace manager to observe logical tab changes across all registered windows:

```csharp
workspaceManager.TabOpened += (_, e) =>
    Log($"Opened {e.Tab.Id} in {e.Window.Id}");

workspaceManager.TabClosed += (_, e) =>
    Log($"Closed {e.Tab.Id} from {e.Window.Id}");

workspaceManager.TabActivated += (_, e) =>
    UpdateActiveDocument(e.Window, e.Tab);

workspaceManager.TabOrderChanged += (_, e) =>
    RefreshTabOrder(e.Window);

workspaceManager.TabTransferred += (_, e) =>
    Log($"Moved {e.Tab.Id} from {e.Source.Id} to {e.Destination.Id}");
```

The manager also exposes `WindowAdded`, `WindowRemoved`, and `ActiveWindowChanged`. Per-window event forwarding is detached when a logical window is removed, including after a workspace-wide close.

Recently closed history exposes explicit release notifications. Subscribe to the tab manager for one logical window or to the workspace manager for all windows:

```csharp
workspaceManager.RecentlyClosedTabsChanged += (_, e) =>
{
    foreach (var tab in e.AffectedTabs)
    {
        switch (e.Reason)
        {
            case RecentlyClosedTabsChangeReason.EvictedByLimit:
            case RecentlyClosedTabsChangeReason.Cleared:
            case RecentlyClosedTabsChangeReason.InvalidatedByTabIdReuse:
                ReleaseRetainedStateIfNoLongerOpenOrRetained(tab);
                break;
            case RecentlyClosedTabsChangeReason.Reopened:
                // The same tab instance is open again; preserve its state.
                break;
        }
    }
};
```

The event carries the exact affected tab instances and a reason. It is raised when entries are evicted by the history limit, when `ClearRecentlyClosed()` is called (including setting `RecentlyClosedLimit` to zero), when a closed entry is invalidated by reusing its tab ID (including when a tab is transferred into a destination window that retains a closed entry with the same ID), and when a tab is reopened. Reducing `RecentlyClosedLimit` also reports every entry trimmed. The workspace-level event includes the owning `WorkspaceWindow`; subscriptions are detached when that window is removed.

## Active-tab removal and atomic close

Set `TabManager.ActiveTabRemovalBehavior` to `Next` (default), `Previous`, `First`, `MostRecentlyUsed`, or `None`.

Use the asynchronous close operations for guarded multi-tab/window shutdown:

```csharp
await tabManager.CloseAllAsync(ConfirmUnsavedChangesAsync);
await workspaceManager.CloseWindowAsync(windowId, ConfirmUnsavedChangesAsync);
await workspaceManager.CloseAllWindowsAsync(ConfirmUnsavedChangesAsync);
```

Each operation snapshots the intended tabs, runs all required unsaved-change guards, and revalidates the original collection before committing. A declined guard, cancellation, or collection change leaves the pre-close collections untouched. Workspace-wide close commits every logical window before publishing lifecycle events.

## Floating-window integration

Tear-off is enabled only when the host supplies both a workspace window ID and the shared `FloatingWindowManager`. The manager must be shared by participating WPF hosts.

## Accessibility and UI Automation

The WPF layer exposes:
- The horizontal tab strip as a UI Automation `Tab` control.
- Each tab header as a `TabItem`, named from its current title.
- An `Invoke` pattern on each tab item that activates it through the same path as a pointer click.
- Independently named close, overflow, new-tab, and window command buttons, with English fallbacks and optional Arabic resources.

This is the initial automation contract. The selection-item pattern, complete keyboard-only audit, and manual validation with screen readers remain part of the accessibility hardening phase.

## Workspace layout persistence

The Core package captures and restores layout metadata without serializing application-owned state:

```csharp
using Tarboosh.TabbedWorkspace.Persistence;

var store = new WorkspaceLayoutFileStore();
await store.SaveAsync("workspace-layout.json", workspaceManager);

var load = await store.LoadAsync(
    "workspace-layout.json",
    tabLayout => new WorkspaceTab(
        tabLayout.Id,
        tabLayout.Title,
        tabLayout.ContentKey,
        state: RehydrateApplicationState(tabLayout),
        isPinned: tabLayout.IsPinned,
        canClose: tabLayout.CanClose,
        tabKey: tabLayout.TabKey));

if (load.Succeeded)
    workspaceManager = load.Workspace!;
else if (load.Status == WorkspaceLayoutLoadStatus.Failed)
    LogWorkspaceRestoreFailure(load.Error, load.PrimaryError);
```

The v1 JSON schema stores window IDs/order, active window/tab, tab instance IDs, TabKeys, ContentKeys, titles, pinned/closable state, and optional normal bounds/maximized state. It never serializes `WorkspaceTab.State`, business records, credentials, arbitrary view models, or WPF visuals.

`WorkspaceLayoutSerializer.Capture`, `Serialize`, `Deserialize`, and `Restore` are available when the application wants to own its storage mechanism. `WorkspaceLayoutFileStore` provides explicit asynchronous save/load, a same-directory temporary write, a `.bak` copy of the previous valid layout, and structured recovery results. Unknown schema versions or invalid layout references are rejected rather than silently repaired.

For WPF hosts, `WorkspaceWindowPlacementTracker` keeps `WorkspaceWindow.Placement` synchronized with the host window and restores saved bounds using device-independent coordinates. It clamps placements to the current virtual screen and falls back to the primary work area when the saved monitor is no longer available.

For debounced autosave, create a `WorkspaceLayoutAutoSave` for the workspace and dispose it when the host lifetime ends:

```csharp
await using var autoSave = new WorkspaceLayoutAutoSave(
    workspaceManager,
    "workspace-layout.json",
    TimeSpan.FromMilliseconds(500));

// Optional: persist the current snapshot immediately before a controlled shutdown.
await autoSave.FlushAsync();
```

The service observes window, tab, selection, ordering, and placement changes, coalesces rapid changes, and reports failures through `SaveFailed`. Automatic missing-content resolver placeholders and schema migration handlers remain follow-up work.

## Themes, design tokens, and localization

Apply a built-in theme and a language dictionary independently to application resources:

```csharp
using System.Windows;
using System.Windows.Media;
using Tarboosh.UI;

ThemeManager.ApplyTheme(Application.Current.Resources, WorkspaceTheme.System);
LocalizationManager.ApplyLanguage(Application.Current.Resources, WorkspaceLanguage.Arabic);
```

Available theme modes are `Light`, `Dark`, `System`, and `HighContrast`. System mode honors Windows High Contrast and otherwise follows the system window appearance. To override selected tokens while retaining a built-in base:

```csharp
var customTokens = new ResourceDictionary
{
    ["Workspace.Accent"] = new SolidColorBrush(Color.FromRgb(0x6B, 0x09, 0xEA)),
    ["Workspace.TabCornerRadius"] = new CornerRadius(10, 10, 0, 0)
};
ThemeManager.ApplyCustomTheme(
    Application.Current.Resources,
    customTokens,
    WorkspaceTheme.Light);
```

Published token families currently include:

| Token | Purpose |
|---|---|
| `Workspace.Surface`, `Workspace.TabSurface`, `Workspace.TabHover`, `Workspace.TabActive` | Workspace and tab surfaces |
| `Workspace.Border`, `Workspace.Foreground`, `Workspace.Muted` | Borders and text |
| `Workspace.Accent`, `Workspace.Focus`, `Workspace.Disabled` | Interaction and focus states |
| `Workspace.Success`, `Workspace.Warning`, `Workspace.Danger`, `Workspace.DangerHover` | Semantic status colors |
| `Workspace.TabCornerRadius`, `Workspace.TabHeaderMargin`, `Workspace.TabHeaderPadding` | Tab geometry |
| `Workspace.TabHeaderMinWidth`, `Workspace.TabHeaderMaxWidth` | Header sizing |
| `Workspace.TabSeparator`, `Workspace.TabActionHover`, `Workspace.TabActionPressed` | Inactive-tab separators and the circular close-button hover/pressed surface |
| `Workspace.TabTransitionDuration` | Header hover/active fade duration (150 ms, or zero when Windows client-area animations are disabled) |

### Default tab-header presentation

The built-in `TabHeader` uses one rounded, clipped root surface. Its title activation button has no stock WPF button chrome; the close action uses a small circular hover target and is `Collapsed` whenever `WorkspaceTab.CanClose` is false. For closable tabs, the close action appears while the tab is active or the pointer is over the header. An inactive tab shows a subtle trailing separator only when its next visual neighbor is also inactive and not hovered; the separator disappears at either side of an active/hovered tab, is omitted after the final tab, and mirrors to the left in RTL.

Pinned tabs use a vector pin glyph, while the Screen Catalog icon remains in its existing icon slot beside the title. The unsaved-change indicator is a small accent dot that stays beside the title whenever `HasUnsavedChanges` is true. Both indicators use the existing `Workspace.Accent` DynamicResource, so consumer accent overrides flow through partial custom themes. This is intentional: dirty state remains discoverable even when the close button is visible, and the dot never changes meaning based on hover.

Header surface fades use the `Workspace.TabTransitionDuration` token. It is 150 ms by default and zero when `SystemParameters.ClientAreaAnimation` is disabled at theme-application time. Reapply the theme after changing that Windows setting during a running session. Tab open/close/reorder movement animations are out of scope for this header-only change.

Built-in strings are available in English and Arabic through `WorkspaceLanguage.English` and `WorkspaceLanguage.Arabic`, including the UI Automation status labels for pinned and unsaved tabs. Language switching updates DynamicResource-based labels and context-menu commands. The host controls layout direction separately; set `FlowDirection="RightToLeft"` for Arabic layouts. Application-specific date/number formatting and translations remain the consumer's responsibility.

## Current prototype boundaries

This remains an evolving public API before the first stable NuGet release:

- The asynchronous `IWorkspaceContentResolver`, explicit consumer/host ownership, and per-host cache contract are implemented; see the section below.
- A standalone MVVM consumer sample is available, but it still uses project references until NuGet packages are produced.
- The optional `TabbedWindow` façade and final stable public API review remain outstanding.
- Public API names may evolve before the first stable NuGet release.

See [the public API specification](../specifications/product-requirements-and-public-api.md) and [ADR-0004](../architecture/decisions/0004-public-api-composition-and-mvvm.md).


## Standalone consumer sample

A runnable consumer-style application is available at [samples/TabbedWorkspace.ConsumerSample](../../samples/TabbedWorkspace.ConsumerSample/README.md). It demonstrates an application-owned `ObservableCollection<DocumentTabViewModel>`, a `DelegateWorkspaceTabItemAdapter<TItem>`, two-way selection, custom header/content templates, adapter-driven metadata updates, adding items, and close confirmation. Run it on Windows with:

```powershell
dotnet run --project samples/TabbedWorkspace.ConsumerSample/TabbedWorkspace.ConsumerSample.csproj
```

The sample uses `ChromelessWindow` and opts into `ShowWindowChromeControls` so the browser-style tab strip shares the window caption row, while still consuming the public `TabbedWorkspace` control rather than reaching into `TabStrip`. It uses project references to the source projects. Once package IDs and package APIs are finalized, the sample will be switched to package references and validated against a local NuGet feed.


## Asynchronous content resolution and lifetime

When a host needs to create views asynchronously, implement `IWorkspaceContentResolver` in the WPF application and assign it to `ContentResolver`. The resolver receives the logical tab, optional workspace-window ID, the owning WPF `HostDispatcher`, and a cancellation token. Use the supplied dispatcher when creating WPF visuals after asynchronous work; do not construct dispatcher-bound views on a background thread. If no resolver is configured, the control continues to present `WorkspaceTab.State` as before.

```csharp
using Tarboosh.UI.Content;

public sealed class AppContentResolver : IWorkspaceContentResolver
{
    public ValueTask<WorkspaceContentResolution> ResolveAsync(
        WorkspaceContentRequest request,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        object view = CreateViewFor(request.Tab.ContentKey, request.Tab.State);
        return ValueTask.FromResult(new WorkspaceContentResolution(
            view,
            WorkspaceContentOwnership.Host));
    }

    private static object CreateViewFor(string contentKey, object? state)
    {
        // Resolve the appropriate WPF view or data-driven content in the application.
        throw new NotImplementedException();
    }
}
```

Configure the control with `ContentResolver="{Binding ContentResolver}"` (or assign the resolver directly). The available retention policies are:

- `WorkspaceContentCachePolicy.None` (default): resolve when a tab becomes active; release host-owned content when another tab becomes active.
- `WorkspaceContentCachePolicy.PerHost`: cache each result inside that particular `TabbedWorkspace` host until its tab is removed or the host unloads.

A resolver result defaults to `WorkspaceContentOwnership.Consumer`, meaning the library will not dispose it. Use `WorkspaceContentOwnership.Host` only when the control should release the returned object; it calls `IAsyncDisposable.DisposeAsync` or `IDisposable.Dispose` when available. Disposal failures are surfaced through `ContentDisposalFailed`.

The control displays `LoadingContent` while resolving and `ErrorContent` when resolution fails. Supply `LoadingContentTemplate` and `ErrorContentTemplate` when these placeholders need custom presentation; the active result uses `ActiveContentTemplate` / `ActiveContentTemplateSelector`. Detailed exceptions are raised through `ContentResolutionFailed`. New activations cancel older requests, and stale results are discarded (and released when host-owned).

The cache belongs to one control/window only. When a logical tab transfers to another host, the source releases its host-owned content and the destination resolves a new view. Keep application state/view models in consumer-owned state; never rely on a WPF visual being moved between windows. See [ADR-0005](../architecture/decisions/0005-content-resolution-and-host-lifetime.md) for the ownership rules.
