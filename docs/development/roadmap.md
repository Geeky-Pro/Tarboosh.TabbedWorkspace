# Development Roadmap

## Completed foundation
- [x] .NET 10 solution and Core/WPF UI separation.
- [x] Core logical tab model, per-window TabManager, WorkspaceWindow, and WorkspaceManager.
- [x] Cross-window logical transfer with tab state preservation.
- [x] Browser-style TabStrip and TabHeader controls.
- [x] Light/Dark resource dictionaries and runtime theme switching.
- [x] Per-tab close guard, pinned ordering, recently closed history, shortcuts, and overflow.
- [x] Drag reorder, live tear-off, floating windows, cross-window merge, and re-attach.
- [x] Initial RTL browser tab layout and direction-aware interaction.
- [x] Windows CI coverage for Core and WPF integration behavior.
- [x] Owner manual validation of the latest live-drag interaction (2026-12-04).

## Phase 1 — Public API and MVVM foundation
- [x] Define the initial public control and host composition surface; optional `TabbedWindow` façade and final API freeze remain.
- [x] Add the embeddable `TabbedWorkspace` composition control, selection/content-template dependency properties, and consumer `ItemsSource` adapter.
- [ ] Implement optional `TabbedWindow` façade by composition.
- [x] Define `IWorkspaceTabItemAdapter` and explicit consumer-owned ItemsSource collection ownership.
- [x] Implement observable ItemsSource Add/Remove/Move/Replace/Reset synchronization, reverse synchronization from manager operations, and guarded removal behavior.
- [x] Add two-way SelectedItem/SelectedIndex synchronization with the Core manager.
- [x] Add active-content template and selector dependency properties.
- [x] Add tab header templates/selectors and item-container customization while retaining the built-in interactive TabHeader container.
- [ ] Add public commands, lifecycle events, and API documentation.
- [x] Add STA integration tests for custom item adapters, item property updates, collection changes, guarded close, and subscription cleanup.
- [x] Add a standalone consumer-style MVVM sample using the public API (project-reference equivalent until NuGet packages exist).

## Phase 2 — Content resolver and lifetime
- [x] Define host content resolver contract (`IWorkspaceContentResolver` in the WPF layer).
- [x] Support asynchronous view creation and cancellation, including delayed close/transfer stale-completion regression tests.
- [x] Define per-host view caching and explicit consumer/host disposal ownership.
- [x] Preserve logical/view-model state across cross-window transfers without moving WPF visuals; destination hosts resolve their own content.
- [x] Add configurable loading/error content and resolver-failure integration coverage.
- [x] Add a dedicated empty-content state/template contract (`EmptyContent` and `EmptyContentTemplate`).

## Phase 3 — Design system and localization
- [x] Publish stable DynamicResource design-token keys for semantic colors and tab geometry.
- [x] Add System/Custom theme modes and High Contrast behavior.
- [ ] Expose the remaining supported control templates and command/context-menu styles (header templates and item-container styling are already available).
- [x] Add built-in English and Arabic resource sets for control labels.
- [x] Add runtime theme and localization tests.

## Phase 4 — Workspace lifecycle
- [x] Add logical TabKey identity and workspace-level duplicate policies (`AllowMultiple`, `ActivateExisting`, `RejectDuplicate`).
- [x] Add configurable active-tab removal behavior (`Next`, `Previous`, `First`, `MostRecentlyUsed`, `None`).
- [x] Add two-phase close orchestration for tab-manager, window, and workspace shutdown.
- [x] Add workspace-wide tab opened/closed/activated/order and transfer events with window-scoped event forwarding.
- [ ] Add ICommand integration, badges, and diagnostics hooks.
- [ ] Add regression tests for cancellation, reentrancy, and callback failures.

## Phase 5 — Persistence
- [x] Define and validate versioned JSON layout schema v1; schema migration support remains pending.
- [x] Serialize logical windows, tabs, TabKeys, ordering, active selection, and optional window placement metadata.
- [x] Restore logical state before WPF hosts resolve views; consumers can rehydrate state through a tab factory.
- [x] Add atomic writes, backup recovery, and structured load failures.
- [x] Add debounced autosave and explicit flush/disposal lifecycle.
- [ ] Add missing-content resolver placeholders.
- [x] Add round-trip, schema validation, and backup recovery tests.
- [ ] Add schema migration tests.

## Phase 6 — Hardening
- [ ] Validate DPI scaling and mixed-DPI multi-monitor transitions.
- [ ] Validate restore behavior when a monitor is disconnected.
- [x] Add initial UI Automation roles and tab activation invoke pattern.
- [ ] Complete selection-item semantics, keyboard-only audit, and screen-reader validation.
- [ ] Profile tab creation, drag, switching, and large tab counts.
- [ ] Verify event unsubscription and memory cleanup.
- [ ] Validate chromeless resize, caption hit testing, and window commands.

## Phase 7 — NuGet and release
- [ ] Finalize package IDs, metadata, versioning, and license metadata with owner approval.
- [ ] Generate XML docs and review public API warnings.
- [ ] Configure SourceLink and symbol packages.
- [ ] Add package README, release notes, and migration guidance.
- [ ] Add CI pack validation and a consumer sample using package references.
- [ ] Test installation from a local NuGet feed.
- [ ] Add opt-in GitHub Packages/nuget.org release workflows.

## Release gates
- Do not publish a stable package before the public API is reviewed and stabilized.
- A package release must pass Windows restore/build/test/pack validation.
- A consumer sample must compile using the produced packages rather than project references.
- Never mark a roadmap item complete without implementation and observed validation evidence.
