# ADR 0004: Public API Composition and MVVM Integration

- Status: Accepted
- Date: 2026-12-04

## Context

The existing implementation is an early-stage engine. Core exposes logical `WorkspaceTab`, `TabManager`, `WorkspaceWindow`, and `WorkspaceManager`; the WPF `TabStrip` currently binds directly to a Core `TabManager`. That is sufficient for the demo but does not yet provide a conventional, application-facing MVVM integration surface.

The library is intended to be embedded in multiple WPF applications, some of which already own their main Window and tab view models. A library that requires a custom top-level Window or forces application view models to inherit from a library type would unnecessarily constrain consumers.

## Decision

### Composition

- The primary public WPF entry point will be an embeddable `TabbedWorkspace` control that can be placed inside an existing Window.
- An optional `TabbedWindow` convenience façade may compose that control for applications that want a ready-made top-level host.
- The embeddable control is the canonical implementation; the Window façade must not duplicate tab logic.
- Chromeless presentation is optional and must not be imposed on applications using the embeddable control.
- The default `TabbedWindow` creates its own `WorkspaceManager`, primary logical window, and floating-window coordinator. An injected manager receives a new primary logical window and defines the close scope for that façade.
- The façade composes `TabbedWorkspace` and forwards its common bindable consumer API; it does not duplicate tab state or lifecycle logic.
- `TabbedWindow` is code-defined and assigns the composed control as its content so consumer applications can use it as a XAML root.
- Closing the façade uses atomic workspace-wide close guards before shutting down floating hosts; cancellation leaves the existing workspace and hosts intact.

### MVVM boundary

- The public WPF surface will expose conventional dependency properties for item source, selection, templates, and customization.
- Consumer-owned item collections remain consumer-owned. The library will not silently take ownership of or independently mutate the bound collection.
- A dedicated adapter/bridge maps consumer items to Core logical tab descriptors. The public API must not require consumer view models to derive from a library base class.
- The existing `TabManager` remains the Core lifecycle engine during migration; the WPF public façade will adapt to it rather than duplicating a second source of truth.
- Imperative library-owned tab collections may be offered as a separate explicit mode, not mixed implicitly with `ItemsSource`.

### Content and visual ownership

- Core stores logical tab identity, metadata, and state only.
- The UI host resolves tab content through an explicit host/application contract.
- A cross-window transfer moves logical state only. The destination WPF host creates/resolves its own view; a live WPF visual is never reparented between windows.
- View caching within a host and logical/view-model state retention across hosts are separate concerns and must have separate documented semantics.

### Compatibility and migration

- Existing low-level Core and WPF APIs remain available while the public façade is introduced.
- Breaking changes to current public types require an explicit migration plan and regression tests.
- The new public API should be designed as a coherent consumer contract before adding package guarantees.

## Consequences

- The first productization milestone is an API/adapter foundation, not a rewrite of the tab engine.
- `ItemsSource` collection synchronization, selection feedback-loop prevention, and item identity mapping require dedicated tests.
- The Window façade is a convenience wrapper, not a requirement for using the library.
- Exact public signatures and the adapter configuration model are specified in the product requirements document and will be refined against implementation prototypes.

## Alternatives considered

1. **Make a custom Window the only entry point:** rejected because it prevents embedding the workspace in an existing application shell.
2. **Require consumer view models to inherit from a library base class:** rejected because it couples host applications to library inheritance and complicates existing MVVM models.
3. **Replace the Core tab engine with a separate WPF-bound collection:** rejected because it duplicates state and violates Core/UI separation.
4. **Store WPF views in Core tab objects to preserve content during transfer:** rejected because it breaks framework independence and visual ownership rules.
