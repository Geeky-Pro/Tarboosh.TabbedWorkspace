# Project Context — Tarboosh.TabbedWorkspace

Last reviewed: 2026-12-04

## 1. Product identity
- **Name:** Tarboosh.TabbedWorkspace
- **Repository:** https://github.com/Geeky-Pro/Tarboosh.TabbedWorkspace
- **Owner namespace:** Geeky-Pro
- **Product type:** Reusable, embeddable browser-style tabbed workspace library for WPF applications.
- **Primary technology:** C#, .NET 10, WPF.
- **Maturity:** Early development. Core lifecycle, browser UI, RTL foundation, live drag, and floating-window lifecycle are implemented. The consumer-facing ItemsSource adapter, header customization, and runnable consumer MVVM sample are implemented; resolver ownership and per-host caching have an initial implementation; layout persistence v1 and atomic backup storage are implemented; schema migrations, missing-content resolver placeholders, lifecycle refinements, and stable NuGet release work remain outstanding; debounced autosave and preview package validation are implemented. SourceLink, local-feed consumer testing, owner license decision, and package publishing remain open.

## 2. Vision and goal
Build a polished, reusable browser-style tabbed workspace that can be embedded in independent WPF applications and distributed through NuGet. The interaction model should feel familiar to users of modern desktop browsers while using an original Tarboosh visual language.

This is a focused tabbed workspace—not a general-purpose IDE docking framework.

## 3. Product scope

### Included
- Horizontal browser-style tabs.
- Active, inactive, hover, pinned, and modified/unsaved states.
- Add, activate, close, reopen, pin, unpin, and reorder tabs.
- Overflow handling, context menus, keyboard shortcuts, and mouse-wheel navigation.
- Light/Dark/System/Custom/High Contrast themes, customizable design tokens/templates, and English/Arabic localization resources.
- Drag-to-reorder, tear-off, re-attach, and cross-window tab merging.
- Per-tab and workspace-level asynchronous close guards.
- MVVM-friendly ItemsSource/selection/template integration.
- Single-instance tab behavior using a logical TabKey separate from tab instance ID.
- Explicit content resolution and view lifetime contracts.
- Versioned JSON workspace layout persistence.
- RTL/LTR, localization, accessibility, DPI/multi-monitor behavior, and performance hardening.
- NuGet packaging and consumer-facing documentation.

### Explicitly excluded
- Vertical tab strips.
- General-purpose docking panels or split-pane/tiling layouts.
- Persistence of business records or document contents.
- Live WPF visual transfer/reparenting between windows.
- Business/application-specific tab models or services.
- Reproducing another product's exact visual design or proprietary assets.

## 4. Technology and solution boundaries
- `src/Tarboosh.TabbedWorkspace`: framework-independent logical state, identity, lifecycle, close orchestration, and persistence contracts. Target: `net10.0`.
- `src/Tarboosh.UI`: WPF controls, templates, styles, themes, host adapters, content presentation, and floating-window behavior. Target: `net10.0-windows`.
- `src/Tarboosh.TabbedWorkspace.Demo`: WPF engine/floating-window reference host.
- `samples/TabbedWorkspace.ConsumerSample`: standalone consumer-style MVVM WPF host; currently project-referenced until preview packages are published to a feed and package-reference validation is completed.
- `tests/Tarboosh.TabbedWorkspace.Tests`: Core unit tests.
- `tests/Tarboosh.TabbedWorkspace.IntegrationTests`: WPF integration tests.
- `docs/`: product requirements, public API specification, architecture, ADRs, and roadmap.

## 5. Architectural principles
1. Core owns logical tab/workspace state; WPF UI resolves content into views.
2. Core must not retain `Window`, `FrameworkElement`, `DispatcherObject`, or visual-tree objects.
3. Cross-window transfer moves logical identity and state; destination host creates/resolves its own view.
4. A consumer's bound ItemsSource remains consumer-owned; a WPF-side adapter synchronizes it bidirectionally with the Core engine without replacing or disposing the collection.
5. The embeddable WPF control is the primary public entry point; an optional Window façade composes it.
6. Do not force application view models to inherit from a library base class.
7. Tab instance ID and logical TabKey are distinct concepts.
8. Closing multiple tabs/windows must validate all close guards before committing removal.
9. Persistence stores layout metadata only, never business document contents or live view instances.
10. Keep host-specific view-model lifetime and content creation under explicit application/library ownership contracts.

## 6. Accepted decisions
- Custom .NET 10 WPF engine using C#.
- Horizontal browser-style tabs only.
- Original Tarboosh visual language; Light/Dark/System/Custom/High Contrast support and independently switchable English/Arabic UI resources.
- Core/UI separation and logical-only cross-window transfer.
- Floating workflows and live drag are implemented foundations; mixed-DPI/multi-monitor validation remains.
- Primary public API will be an embeddable control with an optional Window façade.
- MVVM items are adapted into the existing Core engine; no second competing source of truth.
- Layout-only, versioned persistence.
- No license changes without the owner's explicit decision.

See `docs/architecture/decisions/` and `.agents/DECISIONS.md`.

## 7. Productization roadmap
1. Public API and MVVM foundation.
2. Content resolver, view lifetime, and host composition.
3. Design tokens, themes, templates, and localization.
4. Workspace-wide lifecycle and close orchestration.
5. Versioned JSON persistence and recovery.
6. DPI, accessibility, performance, and memory hardening.
7. NuGet packaging, consumer sample, and release automation.

The detailed requirements and proposed public contract are in `docs/specifications/product-requirements-and-public-api.md`.

## 8. Engineering expectations
- Use clear, idiomatic C# and nullable-aware APIs.
- Keep Core at `net10.0` and free of WPF references.
- Keep WPF-specific dependencies in `Tarboosh.UI`.
- Inspect current source before changing APIs; preserve compatibility where practical.
- Test identity, ordering, activation, collection synchronization, event semantics, close guards, transfers, and failures.
- Design cross-window transfers to be atomic or safely recoverable.
- Avoid unnecessary packages and hidden global state.
- Keep docs, tests, roadmap, and implementation status aligned.
- Report unverified build/CI status honestly.

## 9. Current starting point
Core workspace coordination, browser-style WPF controls, close guards, keyboard navigation, drag reorder, RTL foundation, floating hosts, live pointer-tracked tab drag, the embeddable `TabbedWorkspace` control, the `ItemsSource` adapter foundation, header customization, a runnable consumer-style MVVM sample, and an initial async content resolver with explicit host ownership/per-host caching are implemented. The owner manually validated the latest live-drag interaction on 2026-12-04; mixed-DPI and multi-monitor validation remain separate work.

Consult `.agents/CURRENT_STATE.md` for verified implementation details and remaining validation.
