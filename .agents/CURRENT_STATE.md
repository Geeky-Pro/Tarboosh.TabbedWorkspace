# Current Project State

Last reviewed against repository changes: 2026-12-04

## Overall status
Early development. The Core engine, browser-style WPF UI, close guards, RTL foundation, floating-window lifecycle, and live pointer-tracked tab drag are implemented. The embeddable TabbedWorkspace control now composes the existing TabStrip and exposes manager/selection/content-template properties plus a consumer-owned ItemsSource adapter prototype. The owner manually validated the latest live-drag experience. Header templates/selectors, content lifetime contracts, workspace persistence, hardening, and NuGet release automation remain outstanding.

## Verified implementation
- Core targets `net10.0` and remains independent of WPF visual types.
- WPF UI targets `net10.0-windows`.
- `WorkspaceTab`, `TabManager`, `WorkspaceWindow`, and `WorkspaceManager` provide logical tab/workspace state and cross-window transfer.
- `TabManager.CloseAsync` supports per-tab asynchronous dirty-state confirmation and cancellation.
- Recently closed tab history and reopen behavior are implemented.
- WPF `TabStrip` and `TabHeader` controls provide browser-style presentation, shortcuts, overflow, pinning, close, reorder, and live drag integration.
- Public `IWorkspaceTabItemAdapter`, default `WorkspaceTabItemAdapter`, and `DelegateWorkspaceTabItemAdapter<TItem>` map consumer items to Core tabs without requiring application view-model inheritance.
- `TabbedWorkspace.ItemsSource` supports mutable `IList` + `INotifyCollectionChanged` sources (including `ObservableCollection<T>`), synchronizing Add/Remove/Move/Replace/Reset in both directions.
- Manager/UI close and reorder operations update the consumer collection; external changes update the Core `TabManager`.
- Dirty or non-closable tabs cannot be removed by an external collection change; the item is restored and `ItemsSourceSynchronizationFailed` is raised. Hosts can use `CloseTabAsync` and `ConfirmUnsavedChangesAsync` to execute guarded closes.
- Optional adapter `UpdateTab` callbacks receive consumer `INotifyPropertyChanged` changes; handlers are detached when tabs are removed or the bridge is rebuilt.
- Embedding guide now documents adapter setup, collection ownership, synchronization semantics, and close behavior.
- Initial embeddable `TabbedWorkspace` UserControl composes `TabStrip` and exposes `Manager`, two-way `SelectedItem`/`SelectedIndex`, read-only `SelectedContent`, `ActiveContentTemplate`/`ActiveContentTemplateSelector`, and floating/shortcut options.
- Selection synchronization tracks both active-tab changes and tab-order changes; the content presenter receives the active tab's `State` object.
- Embedding usage is documented in `docs/guides/embedding-tabbed-workspace.md`.
- Light/Dark resource dictionaries and runtime theme switching are implemented.
- Floating WPF hosts, tear-off, re-attach, cross-window merge, and chromeless WindowChrome foundation are implemented.
- RTL layout and direction-aware insertion/navigation are implemented.
- Latest live-drag CI evidence: Windows run #191 passed 40 Core unit tests and 15 WPF integration tests with zero build warnings/errors.
- Owner manually validated the latest live-drag experience on 2026-12-04.
- Mixed-DPI/multi-monitor, accessibility, and performance/memory validation remain outstanding.

## Current API limitations
- `ItemsSource` requires a mutable `IList` that also implements `INotifyCollectionChanged`; plain `IEnumerable` and read-only collections are not supported by the current adapter.
- An initial `TabbedWorkspace` embeddable control now exists. It composes `TabStrip`, exposes `Manager`, selection/content dependency properties, and floating/shortcut options. It is an early API prototype, not yet the final consumer contract; no `TabbedWindow` façade exists.
- `SelectedItem` and `SelectedIndex` dependency properties synchronize with `TabManager.ActiveTab`; `SelectedContent` exposes the active `WorkspaceTab.State` object. `ActiveContentTemplate`/`ActiveContentTemplateSelector` customize its presentation. Header templates/selectors and the full standalone consumer sample remain outstanding.
- `WorkspaceTab.Id` is currently the tab instance identity; workspace-wide uniqueness is not enforced.
- No separate `TabKey` or configurable duplicate policy exists.
- Content resolution is currently demonstrated by host-specific code; no public async resolver/lifetime contract exists.
- Close protection exists per tab; atomic workspace-wide close orchestration does not.
- Themes currently expose Light/Dark dictionaries; stable public token/customization contract and localization are incomplete.
- Versioned JSON workspace layout serialization/restoration is not implemented.
- NuGet package metadata, pack validation, and release workflows are not implemented.

## Productization architecture decisions
- ADR-0004 establishes an embeddable control as the primary entry point and an optional Window façade by composition.
- Consumer-owned ItemsSource collections will be adapted into the existing Core engine; no second source of truth or forced view-model inheritance.
- Cross-window transfer remains logical-only; destination hosts resolve their own WPF views.
- Full requirements: `docs/specifications/product-requirements-and-public-api.md`.

## Validation evidence
- Windows CI run #191 passed Restore, Build, and Test: 40 Core unit tests and 15 WPF integration tests, zero build warnings and errors.
- https://github.com/Geeky-Pro/Tarboosh.TabbedWorkspace/actions/runs/47017877944
- Owner manually confirmed the latest live-drag experience on 2026-12-04.
- Windows CI run #47248630646 passed Restore, Build, and Test for commit `4160c95f10f98e4e90231f7b5c6088620203e2cf`: 40 Core unit tests and 25 WPF integration tests passed; build reported 0 warnings and 0 errors.
- The run validated the initial ItemsSource adapter, guarded close callback, and all current integration tests.

## Next implementation action
1. Add header `ItemTemplate` / selector and item-container customization.
2. Build a standalone consumer-style MVVM sample that exercises application view models through `ItemsSource`.
3. Define the async content resolver and per-host view lifetime contract.
4. Continue refining the public API with tests before freezing NuGet compatibility.
