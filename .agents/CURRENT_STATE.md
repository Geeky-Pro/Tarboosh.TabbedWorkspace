# Current Project State

Last reviewed against repository changes: 2026-12-04

## Overall status
Early development. The Core engine, browser-style WPF UI, close guards, RTL foundation, floating-window lifecycle, and live pointer-tracked tab drag are implemented. The first embeddable TabbedWorkspace control prototype now composes the existing TabStrip and exposes manager/selection/content-template dependency properties. The owner manually validated the latest live-drag experience. Generic consumer ItemsSource adaptation, content lifetime contracts, workspace persistence, hardening, and NuGet release automation remain outstanding.

## Verified implementation
- Core targets `net10.0` and remains independent of WPF visual types.
- WPF UI targets `net10.0-windows`.
- `WorkspaceTab`, `TabManager`, `WorkspaceWindow`, and `WorkspaceManager` provide logical tab/workspace state and cross-window transfer.
- `TabManager.CloseAsync` supports per-tab asynchronous dirty-state confirmation and cancellation.
- Recently closed tab history and reopen behavior are implemented.
- WPF `TabStrip` and `TabHeader` controls provide browser-style presentation, shortcuts, overflow, pinning, close, reorder, and live drag integration.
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
- WPF `TabStrip.Manager` binds directly to one Core `TabManager`; no public consumer-owned `ItemsSource` adapter exists yet.
- An initial `TabbedWorkspace` embeddable control now exists. It composes `TabStrip`, exposes `Manager`, selection/content dependency properties, and floating/shortcut options. It is an early API prototype, not yet the final consumer contract; no `TabbedWindow` façade exists.
- `SelectedItem` and `SelectedIndex` dependency properties synchronize with `TabManager.ActiveTab`; `SelectedContent` exposes the active `WorkspaceTab.State` object. `ActiveContentTemplate`/`ActiveContentTemplateSelector` customize its presentation. Generic view-model `ItemsSource`, header templates/selectors, and the consumer item adapter are not implemented.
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
- Windows CI run #47244736911 passed Restore, Build, and Test for commit `c0eef025f92024050ea268c761b1b36586ca46f0`: 40 Core unit tests and 17 WPF integration tests passed; build reported 0 warnings and 0 errors.
- The run validated the initial WPF control prototype and its two STA integration tests. Later documentation-only commits do not alter source/test code.

## Next implementation action
1. Design and implement the consumer-owned `ItemsSource` adapter with deterministic collection-change and close-guard semantics.
2. Add header templates/selectors and a consumer-style MVVM sample.
3. Define the async content resolver and per-host view lifetime contract.
4. Continue refining the public API with tests before freezing NuGet compatibility.
