# Product Requirements and Public API Specification

- Status: Draft for implementation
- Product: Tarboosh.TabbedWorkspace
- Target: .NET 10 / WPF
- Last updated: 2026-12-04

## 1. Product vision

Turn the existing browser-style WPF workspace engine into a reusable, documented, customizable library that can be embedded in independent WPF applications and distributed through NuGet.

The product is a focused tabbed workspace, not an IDE docking framework. It provides horizontal browser-style tabs, tab lifecycle, optional floating windows, cross-window transfer, theming, RTL, accessibility, and layout persistence.

### Non-goals

- Vertical tab strips.
- Docking panels, split panes, or arbitrary window tiling.
- Business-specific document types, invoice models, or application services.
- Persisting business document contents, view models, or live WPF visuals.
- Requiring consumers to use a chromeless top-level window.

## 2. Supported platform and package shape

| Package | Target | Responsibility |
|---|---|---|
| `Tarboosh.TabbedWorkspace` | `net10.0` | Logical tab/workspace state, lifecycle contracts, identity, close orchestration, persistence DTOs |
| `Tarboosh.UI` | `net10.0-windows` | WPF controls, templates, themes, input, floating-window presentation, content hosting |

- .NET 10 is the initial supported target. Additional target frameworks require a separate compatibility decision.
- Core must remain free of WPF references.
- WPF visuals and dispatcher-bound behavior stay in the UI package.
- Package metadata, XML documentation, symbols, SourceLink, and NuGet publishing are release-readiness work, not prerequisites for early API design.
- Proposed initial package version: `0.1.0` or `0.1.0-preview.1`; final versioning policy is to be approved before first publication.
- Do not change or add license files as part of this work.

## 3. Public composition model

### Primary embeddable control

Provide a reusable `TabbedWorkspace` WPF control (UserControl/custom control) that can be placed inside an existing application Window. This is the primary integration path and must not require a special window frame.

### Optional top-level window

Provide a convenience `TabbedWindow` Window façade for applications that want a ready-made top-level host. It composes the same workspace control and may opt into the existing chromeless frame. It must not be the only way to use the library.

The implemented façade contract is:

- The default constructor creates a `WorkspaceManager`, one primary logical `WorkspaceWindow`, and a `FloatingWindowManager` whose factory creates façade-based floating hosts.
- A supplied `WorkspaceManager` creates a new primary logical window in that manager; the manager is the lifecycle scope closed when the façade closes.
- The façade exposes `WorkspaceManager`, `WorkspaceWindow`, `TabManager`, `Workspace`, and `FloatingWindowManager`, and forwards common ItemsSource, selection, template, content-resolution, command, close-guard, tear-off, and shortcut properties.
- Closing uses the manager's atomic `CloseAllWindowsAsync` operation. Declined guards preserve logical tabs and floating hosts; accepted closes shut down the floating hosts after logical close commits.
- Floating windows compose distinct `TabbedWorkspace` controls and resolve their own views. No WPF visual is transferred between hosts.

### Host responsibilities

The consuming application owns application-specific content creation, navigation, commands, and view-model lifetimes. The library owns tab presentation, logical membership, activation, ordering, close orchestration, and optional workspace layout persistence.

## 4. MVVM and data binding requirements

The WPF public surface should support standard WPF binding patterns:

- `ItemsSource`: bind application tab items without requiring the application to manually populate a library-owned collection.
- `SelectedItem`: two-way binding to the consumer item mapped through `ItemAdapter`; the default adapter maps to the `WorkspaceTab` itself.
- `SelectedTab`: two-way binding to the active logical `WorkspaceTab`.
- `SelectedIndex`: two-way selection synchronization by tab index; `-1` clears active selection without removing tabs.
- Setting `SelectedItem` or `SelectedTab` to `null` likewise clears active selection and presents the empty-workspace state.
- `ItemTemplate` / `ItemTemplateSelector`: customize tab header presentation.
- `ContentTemplate` / `ContentTemplateSelector`: customize active content presentation when the content is data-driven.
- `ItemContainerStyle` and a documented container contract for per-tab state and commands.
- Dependency properties for bindable configuration; routed commands or ICommand integration for user actions.
- Observable collection changes and item property changes must be reflected without duplicate event subscriptions or memory leaks.

### Collection ownership

The public API must explicitly distinguish:
1. **Consumer-owned source** — the application owns and mutates its bound collection.
2. **Workspace-owned collection** — the library exposes a collection for imperative scenarios.

Do not silently mirror two independently mutable collections. The implementation should use a dedicated adapter/bridge between external items and Core logical tab descriptors, with deterministic add/remove/move/reset handling and a documented conflict policy.

Do not force consumer view models to inherit from a library base class. Prefer a small optional interface or a configurable item adapter that maps an application item to tab metadata.

## 5. Tab identity and duplicate policy

Keep two identity concepts separate:

- `Id`: unique identity of one open tab instance, scoped to the entire WorkspaceManager.
- `TabKey`: stable logical identity of a screen/document category, used for single-instance behavior and restoration.

A `TabKey` is not a replacement for `Id`. Multiple tab instances may share a key when the configured policy permits it.

Proposed duplicate policies:

- `AllowMultiple`: every request creates a new tab instance.
- `ActivateExisting`: activate and return the existing matching tab.
- `RejectDuplicate`: refuse the request with a typed result.

Do not implement automatic replacement of an existing tab as the default: it can discard unsaved state. If replacement is ever supported, it must go through the close guard and be an explicit policy.

The uniqueness scope and comparer for TabKey must be configurable at the workspace level, with ordinal comparison as the documented default.

## 6. Content resolution and lifetime

The Core tab descriptor stores metadata and serializable identity/state only. It must never retain a WPF `FrameworkElement`, `Window`, or visual-tree object.

The UI layer provides an explicit content resolution contract, now prototyped through `IWorkspaceContentResolver`:

- Resolve a tab's `ContentKey` and state into a view or data context using `WorkspaceContentRequest`, which exposes the owning host dispatcher for WPF thread-affinity.
- Support asynchronous content creation with cancellation.
- Prevent stale async completions from replacing content after a tab has been closed or superseded; stale host-owned results are released. An integration test covers cancellation after activation changes and late-result disposal.
- Provide configurable `LoadingContent` and `ErrorContent` placeholders and a `ContentResolutionFailed` diagnostic event.
- Provide a dedicated empty-workspace presentation through `EmptyContent` and `EmptyContentTemplate`, separate from loading, active, and error states.
- Return `WorkspaceContentResolution` with explicit `Consumer` or `Host` ownership. Host-owned `IDisposable` / `IAsyncDisposable` content is released when its host lifetime ends.
- `WorkspaceContentCachePolicy.None` recreates on activation; opt-in `PerHost` caching is local to one control and never shared across windows. The default behavior without a resolver remains `WorkspaceTab.State`.

### Retention semantics

Do not expose an ambiguous boolean as the only content-lifetime contract. Provide a documented retention policy, with a possible convenience `IsContentPreserved` property only if its exact mapping is unambiguous.

The API must distinguish:
- Recreating a view when a tab becomes active.
- Caching a view within its current WPF host/window.
- Retaining logical state or view-model state across host transfers.

Cross-window transfer must never move/reparent a live WPF visual. The destination host resolves a new view from the tab's logical key/state. Preserving a view model or application state is separate from preserving a view instance.

## 7. Tab lifecycle and commands

### Workspace identity and duplicate opens

- `WorkspaceTab.Id` identifies one open tab instance; `WorkspaceTab.TabKey` identifies the logical screen/document and defaults to `Id`.
- `WorkspaceManager.OpenTab` applies `DuplicatePolicy`: `AllowMultiple` (default), `ActivateExisting`, or `RejectDuplicate`.
- Direct `TabManager.Add` remains local; consumers requiring workspace-wide duplicate behavior use `WorkspaceManager.OpenTab`.
- Restrictive duplicate policies also prevent transfers into a destination that already contains the same TabKey.

### Active-tab removal

The Core manager exposes `ActiveTabRemovalBehavior`: `Next` (default), `Previous`, `First`, `MostRecentlyUsed`, or `None`.

The public API should cover:

- Add/open tab, activate/select, close, close others, close to the right, close all, pin/unpin, reorder, reopen recently closed.
- Move tab to a new floating window, move to primary window, merge into another workspace.
- Configurable behavior when the active tab is removed: previous, next, most-recently-used, first, or no selection.
- Keyboard shortcuts with opt-out and host-level routing configuration.
- Typed results for expected failures; cancellation should not be reported as an exceptional failure.

### MVVM command integration

The public WPF `TabbedWorkspace` exposes optional `ICommand` hooks for `NewTabCommand`, `ReopenLastClosedCommand`, and `CloseAllTabsCommand`. Each command receives the current `TabManager` as its parameter. If no command is supplied, built-in event/Core behavior remains available. Direct asynchronous methods include `CloseTabAsync` and `CloseAllTabsAsync`.

Additional command coverage for close-others/close-to-right, pin/unpin, and host/window actions remains future work.

### Close guard

Retain per-tab asynchronous close guards and add workspace-level orchestration.

Closing a window or workspace containing multiple tabs must use a prepare/validate phase before committing removals. The public operations are `TabManager.CloseAllAsync`, `WorkspaceManager.CloseWindowAsync`, and `WorkspaceManager.CloseAllWindowsAsync`; all intended tabs must pass their guards and the original snapshots must still be current before any commit. A declined guard or cancellation must not leave a partially closed workspace. The close operation should:
1. Snapshot the intended tab set.
2. For explicit close-all, target only tabs where CanClose is true; for window/workspace shutdown, include every tab. Run required asynchronous unsaved-change guards for every targeted dirty tab regardless of CanClose.
3. Revalidate membership and state after awaits.
4. Commit only after all tabs pass.
5. Report failures/cancellation with enough context for the host.

## 8. Theming and customization

Expose a stable design-token resource contract and use `DynamicResource` for runtime-switchable values.

Token families should include:
- Surfaces, tab states, text, borders, focus, and semantic status colors.
- Typography, spacing, corner radii, shadows, opacity, and animation durations.
- Light, Dark, System, and Custom theme modes; High Contrast must respect system accessibility settings.

Consumers must be able to override styles/templates without replacing internal control logic. Document the supported customization points, including tab header template, item container style, content template, add/close/overflow button styles, context menu style, and optional window command template.

Theme switching must update existing controls at runtime.

## 9. RTL, localization, accessibility, and platform behavior

- Inherit the host's `FlowDirection`; support both LTR and RTL.
- Keep tab order, insertion hit-testing, overflow, New Tab placement, keyboard navigation, and floating drag previews direction-aware.
- Provide English default resources and Arabic resources; strings must be localizable and not hard-coded in control logic.
- Provide keyboard-only operation, visible focus, meaningful automation names/roles, and UI Automation behavior for tabs and commands.
- Respect High Contrast and reduced-motion preferences where applicable.
- Validate 100%, 125%, 150%, and 200% scaling, monitor transitions, and restoring windows after a monitor is disconnected.
- Persist normal bounds and window state using device-independent coordinates with monitor/DPI-aware restoration and safe fallback.

## 10. Workspace persistence

Persistence is layout-only and versioned.

Persist only:
- Workspace/window IDs and ordering.
- Tab IDs, TabKeys, ContentKeys, ordering, pinned state, and active selection.
- Window bounds, normal/maximized state, and primary/floating relationships.
- Optional host-provided small JSON-safe metadata explicitly designated for layout restoration.

Never persist business records, credentials, live views, arbitrary view models, or object graphs.

Requirements:
- JSON schema version and migration strategy.
- Atomic writes and recovery from malformed/incomplete files.
- Debounced autosave and explicit save/restore APIs.
- Missing content resolver keys must produce a recoverable placeholder/error state, not abort the entire restore.
- Restore must create logical state first; each WPF host then resolves its own views.
- Define behavior for duplicate IDs/keys and unknown schema versions.

## 11. Diagnostics and extensibility

- Optional diagnostic/logging hooks without forcing a logging package dependency.
- Lifecycle events for tab opened/activated/closing/closed/moved, workspace created/removed, and restore failures.
- Optional tab badges/notifications and progress state.
- Clear exception boundaries: application callback failures should be observable and must not silently corrupt Core state.
- Public API XML documentation and examples for common scenarios.

## 12. NuGet and developer experience

Before first stable release:
- Explicit PackageId, Version, Authors, Description, RepositoryUrl, PackageTags, PackageReadmeFile, and license metadata consistent with the owner's license decision.
- XML documentation generation and warning review.
- SourceLink and symbol package.
- README, release notes, migration notes, and minimal working samples.
- CI for restore/build/test/pack; validate package contents.
- A consumer sample that references the produced NuGet packages rather than project references.
- Test installation from a local package feed before publishing.
- GitHub Packages and nuget.org publishing should be separate opt-in release workflows.
- Avoid unconditional package generation on every ordinary build; use explicit pack/release steps.

## 13. Quality gates

A milestone is complete only when:
- Core remains WPF-independent.
- API behavior and ownership are documented.
- Unit tests cover state, identity, close, transfer, and failure cases.
- WPF integration tests cover bindings, templates, focus, RTL/LTR, theme switching, and host lifecycle.
- Consumer sample builds using the intended public API.
- Windows CI passes; manual DPI/multi-monitor checks are recorded separately.
- Documentation and `.agents/CURRENT_STATE.md` reflect verified implementation, not planned work.

## 14. Delivery phases

1. Public API and MVVM foundation.
2. Content resolver, view lifetime, and host composition (initial resolver/ownership/cache prototype implemented; further async race, transfer, and lifecycle hardening remains).
3. Design tokens, themes, templates, and localization.
4. Workspace-wide lifecycle and close orchestration.
5. Versioned JSON persistence and recovery.
6. DPI, accessibility, performance, and memory hardening.
7. NuGet packaging, consumer sample, and release automation.

The public API must be stabilized before a stable NuGet release. Preview packages may be used for consumer validation after the API shape is reviewed.
