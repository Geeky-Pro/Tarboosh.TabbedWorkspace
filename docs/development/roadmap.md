# Development Roadmap

For the current consumer-readiness assessment, priorities, and testable phase exit criteria, see the [Consumer-Ready Work Plan](consumer-ready-work-plan.md).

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
- [x] Add the embeddable `TabbedWorkspace` composition control, selection/content-template dependency properties, consumer `ItemsSource` adapter, and application-owned `ApplicationHeader`/`ApplicationToolbar` shell regions below the TabStrip.
- [x] Implement optional `TabbedWindow` façade by composition, with standalone defaults, manager injection, guarded close, and floating-host lifecycle coverage.
- [x] Define `IWorkspaceTabItemAdapter` and explicit consumer-owned ItemsSource collection ownership.
- [x] Implement observable ItemsSource Add/Remove/Move/Replace/Reset synchronization, reverse synchronization from manager operations, and guarded removal behavior.
- [x] Add two-way adapter-backed SelectedItem, logical SelectedTab, and SelectedIndex synchronization, including clearing active selection with null/-1.
- [x] Add active-content template and selector dependency properties.
- [x] Add tab header templates/selectors and item-container customization while retaining the built-in interactive TabHeader container.
- [ ] Add public commands, lifecycle events, and API documentation.
- [x] Add STA integration tests for custom item adapters, item property updates, collection changes, guarded close, and subscription cleanup.
- [x] Add a standalone consumer-style MVVM sample using the public API (project-reference equivalent until NuGet packages exist), including the RTL Arabic application menu and placeholder company-information tab workflow.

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
- [x] Add `ICommand` hooks for New Tab, Reopen Last Closed, and Close All Tabs on the public WPF control.
- [ ] Add tab badges/progress indicators and diagnostics hooks.
- [ ] Add regression tests for cancellation, reentrancy, and callback failures.

## Screen Catalog Phase 4 — State Ownership & Lifecycle Tracking
- [x] Infer effective state ownership from the actual state source when registration ownership is omitted; explicit registration ownership always wins.
- [x] Track library-owned state per workspace and retain it while its tab is open in any workspace window or held in Recently Closed history.
- [x] Preserve the tab's recorded state/ownership across Recently Closed reopen without invoking factories again; transfers do not end state lifetime.
- [x] Dispose library-owned state once after final release from all workspace windows and Recently Closed histories, including history eviction/clear and window removal.
- [x] Prefer async disposal when supported; report disposal failures through non-blocking Screen Catalog diagnostics without interrupting other lifecycle work.
- [x] Cover ownership inference/override, reopen, transfer, eviction, workspace shutdown, shared state references, and sync/async disposal failures with WPF integration tests.

## Screen Catalog Phase 5 — Restore Pipeline & Host Integration
- [x] Add default ScreenCatalog instances to standalone TabbedWorkspace and TabbedWindow hosts, with explicit shared-catalog injection for multi-workspace applications.
- [x] Ensure floating hosts inherit the owning workspace catalog and never create an independent catalog.
- [x] Add OpenScreenAsync to both public host surfaces and marshal calls to the owning WPF dispatcher.
- [x] Add one CatalogContentResolver per WorkspaceManager with tab-ID-to-registration bindings; keep the shared catalog definitions-only and preserve each host's optional inner resolver.
- [x] Connect StateFactory/parameter state creation and RestoreState reconstruction to ScreenStateLifetimeTracker.
- [x] Implement single-flight restore per tab under a workspace lifetime token; host cancellation only cancels that host's wait, and late results after shutdown/permanent tab release are discarded.
- [x] Keep post-commit view/restore failures in the existing content-resolution error pipeline; they never rewrite an already committed ScreenOpenResult to Failed.
- [x] Render screen icons in the default TabHeader, retain dynamic resource updates, and let consumer ItemTemplate/ItemTemplateSelector replace the default header including its icon.
- [x] Add WPF integration coverage for opening/duplicate activation, post-commit view failure, new-open versus persisted restore, cross-host single-flight, host cancellation, Recently Closed reopen, shutdown late-result disposal, floating catalog inheritance, and icon behavior.
- [x] Pass Windows Build/Test #512 (74 Core + 85 WPF integration tests; 0 failed/skipped; 0 build warnings/errors) and NuGet package validation #140 (Core/WPF pack, metadata, consumer restore/build, startup smoke test) on PR #10 head `b55cdd93848fb43ad8ef1dbee322617a70a5301e`.

## Productization Phase 5 — Persistence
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
- [ ] Validate chromeless resize, caption hit testing, and remaining window commands. Caption double-click Normal -> Maximized -> Normal behavior is covered by a WPF integration test.

## Phase 7 — NuGet and release
- [x] Define Core/WPF package IDs, preview version, descriptions/tags, repository metadata, and package README inclusion.
- [x] Generate XML documentation files and suppress only missing-member CS1591 warnings pending the public API documentation pass.
- [x] Configure symbol package generation.
- [ ] Configure SourceLink and inspect symbol package contents.
- [x] Add Windows CI restore/build/test/pack validation and preview artifact upload (no publishing).
- [ ] Decide license metadata with owner approval; no license files were changed.
- [ ] Add release notes and migration guidance.
- [x] Add a separate package-reference WPF consumer smoke-test project and build it against the generated local NuGet feed in CI.
- [ ] Add opt-in GitHub Packages/nuget.org release workflows after approval.

## Release gates
- Do not publish a stable package before the public API is reviewed and stabilized.
- A package release must pass Windows restore/build/test/pack validation.
- A consumer sample must compile using the produced packages rather than project references.
- Never mark a roadmap item complete without implementation and observed validation evidence.
