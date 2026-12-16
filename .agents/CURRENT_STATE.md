## Latest implementation — Updated complete Light and Dark palettes (2026-12-16)

- Replaced the built-in Light and Dark color sets with coordinated cool-neutral surfaces, readable foregrounds, blue accents, and matching success/warning/danger colors.
- Added semantic accent foreground/hover/pressed and input-surface tokens; High Contrast maps them to Windows system brushes.
- ConsumerSample's company form, text boxes, save/cancel/close actions, and application-header buttons now use dynamic theme tokens, including focus and hover states.
- Tab close glyphs and window caption controls use the shared semantic danger/hover palette rather than fixed colors.
- Updated palette-token regressions and ADR 0006.
- Validation: ConsumerSample Debug build succeeded; all 5 `ThemeManagerTests` passed; `git diff --check` reported no whitespace errors.

## Latest implementation — Guarded primary and floating host closure (2026-12-16)

- ConsumerSample now runs workspace close guards before closing floating hosts or the primary window.
- Floating-host close handling defers automatic empty-host closure during async tab removal and clears pending-close markers when the user declines or an error occurs.
- Company edits are discarded only after the tab is actually removed, so a later declined guard cannot discard edits prematurely. Reopening the company page recreates its logical tab when the consumer item remains but its workspace tab is gone.
- Parent-driven shutdown now lets a floating WPF host close if its logical window has already been removed, avoiding a second close-guard attempt after `CloseAllWindowsAsync` succeeds.
- Validation: ConsumerSample Debug build succeeded; two focused Core close-guard tests passed; all 11 `TabbedWindowTests` and 17 `FloatingWindowManagerTests` passed. UI Automation verified floating No/Yes close paths, transferring a dirty company tab to floating then discarding/reopening it in primary, and primary-window No/Yes close paths.

## Latest implementation — Consumer sample header in floating hosts (2026-12-16)

- Extracted the sample's Arabic application menu/theme bar into a reusable `ConsumerApplicationHeader` control.
- The primary and each floating host receive distinct header instances; no WPF visual is reparented between windows.
- Header menu actions operate across the shared workspace. Opening company information activates the existing tab/window or creates it in the host where the menu was used; closing finds its current owner.
- Toggling the theme updates every currently registered host's theme icon.
- The ConsumerSample project builds successfully, and both consumer samples pass startup smoke checks.
- End-to-end UI Automation verification dragged a tab out of the primary window, observed the new floating host, and confirmed its `ملف` menu is present.
- Company form edits now propagate `HasUnsavedChanges` and title changes into the owning `WorkspaceTab` across primary/floating hosts. The consumer-item collection bridge may detach after transfer, so the sample tracks company view-model changes workspace-wide and releases the subscription after final tab removal.
- The sample header uses a visible accent ellipse for modified tabs.
- UI Automation verified direct floating-host edits and edits after transferring the company tab from primary to floating both set the tab's unsaved state; Save and Cancel clear it.

## Latest implementation — Chrome-style TabHeader redesign (2026-12-14)

- Branch: `feat/chrome-tab-header-redesign`, based on main after PR #12 was merged.
- Reworked the header into one rounded root Border with a programmatic top-corner clip so child content cannot bleed outside the tab silhouette.
- Removed stock WPF Button chrome from activation and close actions. The close action is a circular custom template, fully Collapsed when `CanClose=false`, and shown only for closable active/hovered tabs.
- Added a vector pin glyph while preserving the Screen Catalog icon slot beside the title.
- Chosen unsaved-state presentation: a persistent small accent dot beside the title. It does not replace or impersonate the close action on hover.
- Added neighbor-aware inactive-tab separators: a divider appears only between two inactive, unhovered tabs, disappears beside active/hovered tabs, omits the final trailing edge, and mirrors to the left in RTL.
- Added 150 ms surface fades through `Workspace.TabTransitionDuration`; the duration becomes zero when Windows client-area animations are disabled at theme-application time.
- Added theme tokens for separator, close hover/pressed, and motion across Light, Dark, and High Contrast. Pin and unsaved indicators bind directly to `Workspace.Accent`, preserving partial consumer theme overrides.
- Preserved the insertion marker, header automation peer, activation/close event paths, drag capture release, and Screen Catalog icon resolution. Pinned/unsaved UI Automation ItemStatus labels are localized in English and Arabic.
- Added WPF regressions for close visibility across CanClose/active/hover states, separator visibility, pin glyph, persistent unsaved marker, rounded clipping, theme tokens, and reduced-motion duration.
- Validated on PR head `bdbdc8154cd413ca68f4f6bade27c0fbaecab0da`: Build and Test and NuGet package validation both passed. Build completed with 0 warnings and 0 errors; focused regression passed; Core tests 82/82 and WPF integration tests 103/103 passed with no skips. NuGet pack, metadata checks, local-feed consumer restore/build, and consumer startup smoke tests passed. Preview packages were uploaded only as a CI artifact; no NuGet publishing occurred.

# Current Project State

## Latest implementation — floating-window presentation inheritance (2026-12-14)

- Tear-off hosts inherit the registered source WPF window's FlowDirection.
- Floating Width/Height inherit only positive, measured source ActualWidth/ActualHeight values when the factory leaves the corresponding dimension unset; zero/unmeasured dimensions remain untouched.
- Inherited dimensions are capped to the work area of the monitor at the requested tear-off position, or the source host's monitor when no position is supplied; monitor DPI is accounted for.
- Factory-specified dimensions are preserved independently. Title, MinWidth, and MinHeight are intentionally not inherited: title/document identity and minimum constraints belong to the floating host, and inherited minimums could exceed available work area.
- Added WPF regression coverage for RTL sizing/direction, LTR, explicit factory sizing, and reattachment preserving primary RTL.
- Fixed the CI timing race in the focused reused-tab-ID regression: the test now waits for the exact resolved view to become SelectedContent, fails immediately on resolution errors, and retains its timeout and all existing state/disposal assertions.
- The focused regression failure was a test synchronization defect, not a production-code failure. Full Core/WPF and both CI workflows must pass on the final PR head. Do not merge or publish packages as part of this change.

Last reviewed against repository changes: 2026-12-11 (PR #9 merged to `main`; Screen Catalog Phase 5 Restore Pipeline & Host Integration in progress on `feature/screen-restore-host-integration`)

## Latest implementation — non-closable tab shutdown fix (2026-12-14)

- Branch: `fix/non-closable-tabs-window-shutdown`, based on current `main`.
- Explicit `TabManager.CloseAllAsync` now retains tabs where `CanClose=false`, matching browser-style pinned-tab behavior. Individual close requests remain blocked for those tabs.
- Window/workspace shutdown through `WorkspaceManager.CloseWindowAsync` and `CloseAllWindowsAsync` includes all tabs regardless of `CanClose`.
- Dirty non-closable tabs still invoke the unsaved-change guard during shutdown; declining leaves the full workspace unchanged.
- Added Core tests and WPF integration tests covering both operation paths and dirty-tab cancellation.
- Fixed active-tab replacement after explicit close-all filtering by rebasing the original active index over removed predecessors; Next and Previous now select the adjacent surviving tab (A/B/C/D/E/F selects E or C when D is active).
- Added a Recently Closed limit-boundary test that verifies batch eviction order, the retained entry, and Reopen behavior.
- Updated ADR 0007, README, embedding guide, public API requirements, and this changelog/state record.
- Full local/CI validation has not yet been recorded. Open a PR and verify complete Core/WPF suites before merge. Do not publish NuGet packages as part of this fix.

## Overall status
Early development. The Core engine, browser-style WPF UI, close guards, RTL foundation, floating-window lifecycle, and live pointer-tracked tab drag are implemented. The embeddable `TabbedWorkspace` remains the canonical control, and the optional `TabbedWindow` façade composes it with a workspace manager and floating-host factory. Header customization, consumer MVVM adapters, content resolution, layout persistence, preview packaging, and consumer samples are implemented; ADR 0011 enforcement is merged through PR #5, Core G1/G5 prerequisites through PR #6, Screen Catalog registration/typed-null identity through PR #7, and state ownership/lifetime tracking through merged PR #9. Phase 5 includes the workspace-catalog identity fix. The pre-cancelled-open regression and README Screen Catalog overview were committed in code/test commit `b10cb9fc3ec9ec54ce8ad76f42cf8cbd54f9cfb1`; GitHub Actions Build and Test and NuGet package validation both passed on that exact SHA. Subsequent commits on PR #10 correct documentation status; fresh CI is running for the documentation updates.

## Latest PR review (2026-12-11)

- PR #10's shared-`ScreenCatalog` Codex finding is implemented in commit `6a5dd19`: the resolver pins the catalog reference and rejected host changes roll back. A shared-workspace regression verifies icon lookup and open/restore behavior use the same definitions. The review thread remains open until reviewed on a current SHA.
- The pre-cancelled `OpenScreenAsync` regression (no tab, state factory, or view factory effects) and concise README Screen Catalog overview/link were committed and pushed in `b10cb9fc3ec9ec54ce8ad76f42cf8cbd54f9cfb1`. GitHub Actions Build and Test and NuGet package validation both passed on that SHA.
- The PR #8 floating-host factory finding is addressed in the current implementation by reading the current primary catalog when creating floating hosts; its existing inheritance test passes. The PR #8 thread remains open remotely.
- The two other PR #10 Codex threads are resolved/outdated on GitHub and were checked against the exact-tab binding and workspace-lifetime code/tests.
- PR #8 and #10 overlap in the Screen Catalog public/host API and WPF controls. Do not merge both branches; reconcile unique changes deliberately before deciding the fate of PR #8.

## Screen Catalog readiness (2026-12-11)

- ADR 0012 is accepted, and `docs/development/screen-catalog-public-api-design.md` is approved for implementation.
- The accepted design is the implementation contract. Phase 3 registration/identity and Phase 4 state ownership/lifetime are merged; Phase 5 host integration and restore are under validation on the current feature branch.
- Implementation order: (1) enforce ADR 0011 single-primary ownership (merged through PR #5), (2) implement the Core G1/G5 prerequisites (PR #6), then (3) implement the UI-layer Screen Catalog, state lifetime tracking, restore pipeline, and host integration.
- G1/G5 implementation and focused Core tests were merged through PR #6. Build and Test #473 passed on merge commit `a8f9be4`; NuGet validation #103 passed on PR #6 head `8f709239` before merge.
- The documentation alignment was merged to `main` in PR #4; its accepted design and roadmap are now the baseline for this branch.

## ADR 0011 enforcement status (2026-12-10)

- Implemented on `feature/adr-0011-single-primary-enforcement` and merged into `main` through PR #5.
- `FloatingWindowManager` now reserves primary ownership per `WorkspaceManager` through a UI-layer weak-key registry, so separate coordinator instances cannot register competing primary hosts.
- `TabbedWindow` reserves ownership before creating its logical primary window; a rejected second injected host therefore cannot leave an orphan logical window.
- Replacing the injected manager reserves the destination before shutting down the current coordinator, so an already-owned destination is rejected without tearing down the active workspace.
- Ownership is released after successful coordinator shutdown; if shutdown fails while reattaching tabs, the coordinator restores its retryable state and retains primary ownership until a later shutdown attempt succeeds. Floating hosts continue to share their primary coordinator and do not claim primary ownership.
- Contract tests replace the former multiple-primary reproduction and cover direct duplicate registration, constructor injection, dependency-property injection, and reuse after primary shutdown.
- These changes stay in `Tarboosh.UI`; Core remains WPF-independent. The reconciliation commit is documentation/tree integration only: the Phase 1 source and test blobs are carried over byte-for-byte from the existing PR #5 head.

## Screen Catalog Core prerequisites — G1/G5 (2026-12-10)

- Implemented on `feature/screencatalog-core-g1-g5` in PR #6; owner review is pending and fresh CI is required after retargeting to the merged `main`.
- G1 adds the factory-based `WorkspaceManager.OpenTab(windowId, tabKey, factory, policyOverride, index, activate)` overload. Duplicate decision, factory invocation, and add are synchronous; the factory is skipped for `ActivatedExisting` and `Rejected`, per-call policy overrides do not mutate the manager default, and a mismatched returned `TabKey` throws before mutation.
- For the factory overload, a `Rejected` result identifies the existing duplicate in `Window` and `Tab`; the legacy object-based overload retains its existing result behavior.
- G5 adds `TabManager.RecentlyClosedTabsChanged`, `WorkspaceManager.RecentlyClosedTabsChanged`, affected-tab snapshots, and reasons for history-limit eviction, clear, reopen, and tab-ID reuse invalidation.
- Added `TabManager.ClearRecentlyClosed()`; reducing the history limit and setting it to zero also publish the affected entries.
- Close-all history evictions are collected during commit and published after the tab collection is committed. Reopen/ID-reuse notifications carry the exact tab instances.
- Transfer-in also invalidates a destination recently-closed entry with the incoming tab ID and publishes `InvalidatedByTabIdReuse` after the destination collection mutation.
- Core remains `net10.0` and WPF-independent. The Screen Catalog UI layer and state lifetime tracker are not implemented in this milestone.


## Screen Catalog API — Phase 3 (2026-12-11)

- Started on independent branch `feature/screen-catalog-api`, based directly on merged `main` at `a8f9be4187fd753001bc72dd12c60ae04e8e4d93`.
- Added application-level `ScreenCatalog` with ordinal/case-sensitive screen-key lookup, unique ContentKey enforcement, registration snapshots, and registration notification.
- Added `ScreenKey` and `ContentKey` value types; ContentKey defaults to the ScreenKey when omitted.
- Added typed and untyped registration builders, including typed parameter selectors/factories and a per-host view factory context.
- Added shareable `ScreenIcon` descriptors (image, resource key, or DataTemplate), `ScreenStateOwnership`, restore context, and `ScreenOpenResult` outcome vocabulary.
- Added focused WPF integration tests for lazy registration, duplicate key/content-key rejection, ordinal identity, typed delegate mapping, default view creation, icon metadata, and unknown-key lookup.
- Added `docs/guides/screen-catalog.md`. This is the definition/API milestone only; `OpenScreenAsync`, catalog resolver/host wiring, lifetime tracking, default-header icon rendering, and restore pipeline are not yet implemented.
- Windows Build and Test #487 passed on commit `0e89cd0`: 74 Core tests + 69 WPF integration tests passed, with 0 build warnings/errors. NuGet package validation #117 also passed on the same commit, including Core/WPF packing, package metadata/dependency verification, local-feed PackageReference consumer restore/build, startup smoke test, and artifact upload. Validation was performed by Windows GitHub Actions; no local Windows build/test was run here.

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
- `TabbedWorkspace` exposes `ItemTemplate`, `ItemTemplateSelector`, and `ItemContainerStyle`; these flow through `TabStrip` to the built-in `TabHeader`, preserving its activation, close, context-menu, and drag behavior.
- Embedding guide now documents adapter setup, collection ownership, synchronization semantics, close behavior, and the runnable consumer sample.
- Added `samples/TabbedWorkspace.ConsumerSample`, a standalone WPF application that consumes the public `TabbedWorkspace` control using an application-owned `ObservableCollection<DocumentTabViewModel>` and `DelegateWorkspaceTabItemAdapter<TItem>`.
- The consumer sample demonstrates two-way logical tab selection, custom header/content templates, adapter-driven title/dirty-state updates, collection additions, and host-provided dirty-close confirmation. It uses project references until NuGet packages are available and does not depend on `TabStrip` internals.
- The consumer sample and embedding guide declare `ItemAdapter` before `ItemsSource` so initial reconciliation has the consumer-item mapping available; debugger validation confirmed the custom adapter is active before the first consumer item is mapped.
- Added the consumer sample project to the solution and documented its run instructions in the repository README and embedding guide.
- Both consumer samples apply the built-in Light theme through `ThemeManager` during App initialization; the project-reference sample no longer loads a nonexistent theme pack URI.
- `scripts/smoke-test-consumer-samples.ps1` launches both samples and verifies their expected main windows; the package-validation workflow runs this startup check after building them.
- The consumer sample now uses `ChromelessWindow`, preserving the original browser-like experience: horizontal tabs share the caption row with minimize/maximize/close controls. It continues to consume the public `TabbedWorkspace` control and MVVM adapter; it does not use `TabStrip` internals.
- Added opt-in `TabbedWorkspace.ShowWindowChromeControls` (default `false`). When enabled by a host using `ChromelessWindow`, the control composes reusable window commands beside the tab strip. Ordinary WPF `Window` hosts retain the existing embedded layout by default.
- Initial embeddable `TabbedWorkspace` UserControl composes `TabStrip` and exposes `Manager`, two-way consumer `SelectedItem`, logical `SelectedTab`, and `SelectedIndex`, read-only `SelectedContent`, `ActiveContentTemplate`/`ActiveContentTemplateSelector`, and floating/shortcut options.
- Public `TabbedWindow` composes that control, creates a primary logical window and floating-host factory by default, optionally accepts a `WorkspaceManager`, and exposes the logical window, `TabManager`, composed control, and floating coordinator.
- Ownership contract decided (ADR 0011, accepted 2026-12-09): one `WorkspaceManager` supports exactly one primary host plus the floating hosts created through its `FloatingWindowManager`. Sharing one manager between multiple independent primary `TabbedWindow` instances is out of contract; the existing reproduction test records the pre-contract behaviour (a workspace-wide close from one primary clears shared logical state while another primary stays visible). Remaining follow-up is enforcement only: a fail-fast guard at primary registration / injected-manager attach, and conversion of the reproduction test into contract tests.
- `TabbedWorkspace` now exposes application-owned `ApplicationHeader` and `ApplicationToolbar` regions that compose after the tab strip and before the active workspace content.
- `TabbedWorkspace.ConsumerSample` now includes an Arabic RTL `بيانات الشركة` menu workflow. It is a visual placeholder: it does not integrate the accounting application's real `Frm_Company_Info`, database services, or ERP business logic.
- `TabbedWindow` forwards the common consumer binding surface, synchronizes selection without pushing default null/-1 values into the child, closes the managed workspace through atomic close guards, and preserves tabs/floating hosts when close is canceled.
- Setting `SelectedItem`/`SelectedTab` to `null` or `SelectedIndex` to `-1` clears active selection without closing tabs; the empty-content presentation is shown. Selection synchronization tracks manager activation and tab-order changes.
- Embedding usage is documented in `docs/guides/embedding-tabbed-workspace.md`.
- Built-in Light/Dark/System/High Contrast themes and consumer Custom token overrides are implemented through ThemeManager. Semantic DynamicResource tokens cover colors and tab geometry.
- English and Arabic built-in UI strings are independently switchable through LocalizationManager; host FlowDirection remains an explicit application choice.
- WPF integration tests cover theme replacement, custom token overrides, High Contrast resources, and English/Arabic switching.
- Floating WPF hosts, tear-off, re-attach, cross-window merge, and chromeless WindowChrome foundation are implemented.
- Dragging the only tab in a floating host now moves the existing host window itself; dragging from a floating host with multiple tabs continues to create a separate floating drag host. A successful drop closes the now-empty original host after the drag hold is released.
- Consumer sample New Tab is wired through one code-behind subscription only; removed the duplicate XAML event hookup that caused two tabs to be added per click.
- RTL layout and direction-aware insertion/navigation are implemented.
- Latest live-drag CI evidence: Windows run #191 passed 40 Core unit tests and 15 WPF integration tests with zero build warnings/errors.
- Owner manually validated the latest live-drag experience on 2026-12-04.
- Mixed-DPI/multi-monitor, accessibility, and performance/memory validation remain outstanding.

## Current API limitations
- `ItemsSource` requires a mutable `IList` that also implements `INotifyCollectionChanged`; plain `IEnumerable` and read-only collections are not supported by the current adapter.
- `TabbedWindow` now exists as an optional convenience façade; the embeddable `TabbedWorkspace` remains the primary path for existing application shells.
- Multi-primary sharing of one `WorkspaceManager` is explicitly unsupported under ADR 0011. The fail-fast ownership guard and contract tests are implemented on PR #5; Windows Build/Test and NuGet package validation passed.
- `SelectedItem` synchronizes with the active consumer item through `ItemAdapter`; `SelectedTab` exposes the active logical `WorkspaceTab`, and `SelectedIndex` exposes its index. The default adapter maps `SelectedItem` to the tab itself. `SelectedContent` exposes the active `WorkspaceTab.State` object. Header templates/selectors and the standalone consumer sample are implemented; the sample binds both selection forms.
- Selection clearing is supported through `TabManager.ClearActiveTab`; the tab collection remains unchanged, and the control synchronizes all selection properties to null/-1.
- `WorkspaceTab.Id` identifies a tab instance and is unique within each `TabManager`; `TabKey` identifies a logical screen, with configurable workspace-wide duplicate policies applied through `WorkspaceManager.OpenTab`.
- The WPF async content resolver now has regression coverage for close-during-load, cross-window transfer-during-load, and reused-ID races. Active request cancellation and per-host content caching use `WorkspaceTab` reference identity so a delayed removal notification cannot affect a replacement tab with the same ID.
- Windows CI run #47264956660 passed Restore, Build, and Test for commit `3f3444a77151bdc5da7b41bbd6ace4c3bd2d091a`, covering resolver close/transfer races and the empty-content API.
- `TabbedWorkspace` exposes separate `EmptyContent` and `EmptyContentTemplate` presentation settings, distinct from active, loading, and error states; default empty text is “No tab selected.”
- Core exposes `WorkspaceManager.OpenTab` with `TabKey`-based `AllowMultiple`, `ActivateExisting`, and `RejectDuplicate` policies; direct `TabManager.Add` remains local by design.
- `WorkspaceManager` forwards per-window `TabOpened`, `TabClosed`, `TabActivated`, and `TabOrderChanged` events across the workspace and detaches subscriptions when a window is removed. Existing `WindowAdded`, `WindowRemoved`, `ActiveWindowChanged`, and `TabTransferred` events remain.
- Active-tab removal is configurable (`Next`, `Previous`, `First`, `MostRecentlyUsed`, `None`).
- Atomic two-phase close is implemented for `TabManager.CloseAllAsync`, `WorkspaceManager.CloseWindowAsync`, and `WorkspaceManager.CloseAllWindowsAsync`; guards run before mutation and snapshots are revalidated before commit.
- `ThemeManager` supports Light, Dark, System, High Contrast, and Custom token overrides; `LocalizationManager` switches built-in English/Arabic strings. Long-term API compatibility and broader accessibility validation remain outstanding.
- Core layout persistence v1 captures/restores logical windows, tab IDs/TabKeys/ContentKeys/order/pinned/closable state, active selections, and optional DIP window placement. `WorkspaceTab.State` is never serialized; consumers can rehydrate state with a tab factory.
- `WorkspaceLayoutFileStore` provides same-directory temporary writes, a `.bak` previous-version copy, structured load results, and backup recovery after malformed/unsupported primary layouts. Debounced autosave is implemented with tab/window/placement change observation, debounce coalescing, explicit `FlushAsync`, and async disposal. Schema migrations and missing-content resolver placeholders remain outstanding.
- `FloatingWindowManager` tracks primary and floating WPF window placement through `WorkspaceWindowPlacementTracker`; saved bounds are clamped to the current virtual screen with primary-work-area fallback when off-screen.
- NuGet Core/WPF preview package metadata, XML docs, README inclusion, symbol package generation, Windows pack validation, and local-feed consumer build/startup validation are implemented; publishing, SourceLink, and release automation remain outstanding.

## Productization architecture decisions
- ADR-0004 establishes an embeddable control as the primary entry point and an optional Window façade by composition.
- ADR-0011 establishes single-primary workspace ownership: one `WorkspaceManager` per primary host, floating hosts subordinate to it, second-primary registration to fail fast once the guard lands.
- Consumer-owned ItemsSource collections will be adapted into the existing Core engine; no second source of truth or forced view-model inheritance.
- Cross-window transfer remains logical-only; destination hosts resolve their own WPF views.
- Full requirements: `docs/specifications/product-requirements-and-public-api.md`.

## Validation evidence
- P0 local Release validation: full solution build succeeded with zero warnings/errors; 64 Core tests and 54 WPF integration tests pass.
- GitHub P0 validation: Build and Test run #453 succeeded at commit `160d92f6fc3505113f7fc5b9c0cf116e44b5cf43`: 64 Core and 54 WPF tests passed with 0 build warnings/errors.
- GitHub NuGet package validation run #76 succeeded at the same commit: restore/build/tests, Core/UI pack, README/nuspec/dependency verification, local-feed consumer restore/build, and startup smoke check all passed.
- Both preview packages were packed to a temporary local feed; the PackageReference sample restored and built with zero warnings/errors, and the Debug smoke check detected both consumer windows. GitHub Actions CI status must be rechecked after the caption-test correction is pushed.
- Local `dotnet build Tarboosh.TabbedWorkspace.sln --configuration Release --no-restore` succeeded; restore emitted NU1900 because NuGet vulnerability data was unreachable.
- Full solution Debug test run passed: 64 Core tests and 47 WPF integration tests; NU1900 warnings reported unreachable NuGet vulnerability data.
- Both consumer sample executables were built, including the PackageReference sample restored from the updated temporary local feed; `scripts/smoke-test-consumer-samples.ps1 -Configuration Debug` observed both expected main windows after the selection API changes. The updated GitHub Actions workflow has not yet been run.
- Windows CI run #191 passed Restore, Build, and Test: 40 Core unit tests and 15 WPF integration tests, zero build warnings and errors.
- https://github.com/Geeky-Pro/Tarboosh.TabbedWorkspace/actions/runs/47017877944
- Owner manually confirmed the latest live-drag experience on 2026-12-04.
- Windows CI run #47249101925 passed Restore, Build, and Test for commit `1f8b00a1062cdb0760fbc397ed2ae853833adc45`: 40 Core unit tests and 26 WPF integration tests passed; build reported 0 warnings and 0 errors.
- Windows CI run #47250565427 passed Restore, Build, and Test for commit `6b220e5464034226558fd06276973418b85f85e0`: 40 Core unit tests and 27 WPF integration tests passed; build reported 0 warnings and 0 errors. This run includes the full TabbedWorkspace → TabStrip → TabHeader template/selector/style forwarding and serialized WPF test execution.
- Windows CI run #47253278560 passed Restore, Build, and Test for commit `1675f1bb649cee52279525accca448f223f28c8e`, including the new consumer sample project: 40 Core unit tests and 27 WPF integration tests passed; build reported 0 warnings and 0 errors. The sample compiled successfully as part of the solution.
- Windows CI run #47254732293 passed Restore, Build, and Test for commit `2c9445a2da2bce12244225a668245d2298eb9a48`: 40 Core unit tests and 30 WPF integration tests passed; build reported 0 warnings and 0 errors. This includes initial resolver caching, host-owned disposal, error handling, loading/error template selection, cancellation on tab activation changes, and stale host-owned result disposal.

## Next implementation action
1. Complete Windows Build and Test plus NuGet package validation for the Phase 5 branch and review the resulting PR.
2. Merge only after explicit owner approval.
3. Continue consumer-facing restore-failure policy, persistence migration/recovery, accessibility, and mixed-DPI/multi-monitor validation.

- The consumer sample now composes a shared `WorkspaceManager` and `FloatingWindowManager`, registers its primary chromeless host, and supplies `WorkspaceWindowId` plus the shared floating manager to the public `TabbedWorkspace` control. This enables the existing pointer-tracked `TabDragSession` path in the consumer sample rather than falling back to the non-workspace legacy drag path.
- Floating sample windows are created as chromeless hosts containing the public `TabbedWorkspace` control, using the transferred tab's retained `WorkspaceTab.State` for content. The primary consumer collection remains the source of truth for its host; the floating host deliberately does not attach a second ItemsSource bridge to the same logical tabs.
- Windows CI run #47263542351 (run #295) passed Restore, Build, and Test for the single-tab floating-window drag and duplicate New Tab fixes. Manual pointer-interaction validation in the consumer sample remains outstanding.

- Follow-up CI initially caught a C# namespace/type ambiguity in the floating-host sample constructor; the type is now explicitly qualified as `Tarboosh.UI.Controls.TabbedWorkspace`. A new Windows CI run for the corrected source commit is in progress; the earlier failed run is not treated as validation evidence.

- Windows CI run #47266626519 (run #338) passed Restore, Build, and Test for commit `d7d8ae74d12f4e1b8f8a9408ac0c3bb34ddf0491`, including theme/localization tests.

- Windows CI run #47267329516 (run #352) passed Restore, Build, and Test: 53 Core tests and 38 WPF integration tests, 0 build warnings/errors, for commit `e0e7b6123d4be5a144a1bf72b4f9fc89226b5e9e`.

- Windows CI run #47268412417 (run #375) passed Restore, Build, and Test: 58 Core tests and 40 WPF integration tests, 0 build warnings/errors, for commit `92a003008452c2fac711e471ea56724977907f12`.
- WPF UI Automation now exposes `TabStrip` as a Tab control and `TabHeader` as an invokable TabItem named from its title. Windows CI run #47269632844 passed: 60 Core tests and 42 WPF integration tests, 0 build warnings/errors.
- NuGet preview packaging is configured for `Tarboosh.TabbedWorkspace` (`net10.0`) and `Tarboosh.UI` (`net10.0-windows`) at `0.2.0-preview.1`; Windows CI verifies both `.nupkg` and `.snupkg` artifacts, README inclusion, and the UI-to-Core dependency. No package publishing is configured.
- Added `TabbedWorkspace.PackageConsumerSample`, a separate WPF sample that uses PackageReference for both preview packages; the packaging workflow restores and builds it against a temporary local NuGet feed.

- Windows CI run #391 passed Restore, Build, and Test for commit `50d613c3071eb6fd78aef660bf54b865c920e627`: 60 Core tests and 40 WPF integration tests, 0 build warnings/errors.

- NuGet package validation run #14 passed Restore, Build, Test, Pack, package dependency/README/symbol verification, and artifact upload for commit `85b0ddde53b1d0ff2e5f31a6cfa44141f311765a`: 63 Core tests, 42 WPF integration tests, 0 warnings/errors. https://github.com/Geeky-Pro/Tarboosh.TabbedWorkspace/actions/runs/47270779805

- Latest branch-head Windows CI run #429 and NuGet package validation run #22 passed for commit `0c96c72172eff9579c649f938fcca9a8d4fa0d78`; package artifacts and dependency/README/symbol checks succeeded. https://github.com/Geeky-Pro/Tarboosh.TabbedWorkspace/actions/runs/47271013209


## Screen Catalog typed registration correction (2026-12-11)

- Codex P2 finding addressed: singleton behavior is now determined by registration metadata (ParametersType), not by whether the runtime parameters object is null.
- Typed registrations retain parameterized identity and workspace duplicate-policy behavior for null/omitted parameters. A typed TabKeySelector can receive null; without a selector, each open receives a fresh unique key.
- Parameterless registrations retain their screen-key identity and default ActivateExisting behavior.
- Added a WPF integration regression test covering nullable typed registrations, null selector input, fresh identity without a selector, workspace policy inheritance, and unchanged parameterless singleton behavior.
- [Build and Test #494](https://github.com/Geeky-Pro/Tarboosh.TabbedWorkspace/actions/runs/48658738744) passed on head `ec45327ad9c59f8793165444033594e25a17b9dc`: 74 Core tests + 70 WPF integration tests passed; build completed with 0 warnings and 0 errors.
- [NuGet package validation #124](https://github.com/Geeky-Pro/Tarboosh.TabbedWorkspace/actions/runs/48658738785) passed on the same head: solution build/tests, Core/WPF package packing, metadata/dependency verification, local-feed PackageReference consumer restore/build, startup smoke test, and artifact upload all succeeded.

## Screen Catalog — Phase 4 State Ownership & Lifecycle Tracking (2026-12-11)

- Started on independent branch feature/screen-state-lifecycle, based directly on merged main at 3ae19912243fe6f61fdc2d7c935c78ce59100737 (PR #7 merge).
- Added source-based ownership inference: StateFactory and RestoreState produce Library-owned state; state adopted directly from caller parameters is Consumer-owned; an explicit ScreenRegistration.StateOwnership always overrides inference.
- Added an internal per-workspace ScreenStateLifetimeTracker that consumes workspace tab-close, Recently Closed history-change, and window-removal notifications. It reconciles by exact tab reference against every open window and Recently Closed history.
- Reopen retains the existing tab/state/ownership record; transfer does not dispose because the destination already owns the same logical tab by the time the source close notification is published.
- Library-owned disposable state is released once after its final tracked tab reference leaves all workspace windows and Recently Closed histories. Shared state instances are reference-counted; consumer ownership prevents library disposal.
- IAsyncDisposable is preferred over IDisposable. Disposal failures are converted to ScreenCatalog.Diagnostic events (StateDisposalFailed); diagnostic handlers are isolated so failures do not block other lifecycle operations.
- Added WPF integration coverage for ownership inference/overrides, close/reopen, cross-window transfer, history eviction, window removal/workspace shutdown, shared state references, and sync/async disposal failures.
- Implementation was completed and merged to `main` through PR #9. Build and Test #499 passed on the validated PR head `48a00ca74212b852ba84d76e9cc9a47151bbdfed` (74 Core + 79 WPF integration tests; 0 failed/skipped; 0 build warnings/errors). NuGet package validation #128 passed on the same head, including package packing, consumer restore/build, startup smoke tests, and artifact upload.


- PR #9: https://github.com/Geeky-Pro/Tarboosh.TabbedWorkspace/pull/9 — Phase 4 state ownership/lifetime tracker, source-based ownership inference, and non-blocking disposal diagnostics. Merged to `main`; CI passed on its validated head `48a00ca74212b852ba84d76e9cc9a47151bbdfed` (#499 and #128).


## Screen Catalog — Phase 5 Restore Pipeline & Host Integration (2026-12-11)

- Started independent branch `feature/screen-restore-host-integration` from `main` at merge commit `bca7a818fb9a3c8c05faf294d05c0fa11fc1585f` (PR #9 merge).
- Added default `ScreenCatalog` instances to standalone `TabbedWorkspace` and `TabbedWindow`; both expose `OpenScreenAsync`. Applications can explicitly inject one shared catalog. Floating hosts inherit the primary workspace catalog and cannot create or replace it independently.
- Added one UI-layer `CatalogContentResolver` per `WorkspaceManager`. Its tab-ID binding map is workspace-scoped; the shared `ScreenCatalog` remains definitions-only. Per-host adapters preserve each host's optional inner resolver.
- Added dispatcher-marshaled atomic screen opening, registration-driven tab keys and duplicate policies, caller/state-factory state creation, and post-commit result semantics.
- Connected persisted-tab state restoration to the per-workspace resolver. Restore operations are single-flight per tab under the workspace lifetime token; cancelling one host only cancels that host's wait. Recently Closed reopen reuses its registration binding and never reruns the restore delegate.
- Workspace shutdown/final-window removal cancels the lifetime token. Late restore results are discarded and never written to `WorkspaceTab.State`; library-owned discarded state is disposed unless the tracker already knows the instance is shared, consumer-owned, or disposed.
- Post-commit view/restore failures flow through the existing content-resolution error presentation and diagnostics; they do not convert an already committed `ScreenOpenResult` into `Failed`.
- Added default header icon rendering with dynamic resource support. A consumer `ItemTemplate` or `ItemTemplateSelector` replaces the full default header content, including the icon.
- Added WPF integration tests for open/duplicate activation, view failure after commit, new-open versus persisted restore, cross-host single-flight, independent host cancellation, Recently Closed reopen, restore failure diagnostics, late-result disposal, floating catalog inheritance, and dynamic header icons.
- PR #10 is open: https://github.com/Geeky-Pro/Tarboosh.TabbedWorkspace/pull/10. Initial Phase 5 validation passed on code/test head `b55cdd9` (Build/Test #512: 74 Core + 85 WPF integration tests; 0 failed/skipped; 0 build warnings/errors; NuGet #140: package/consumer validation). Two Codex P2 findings were then fixed: exact tab-instance identity for ID reuse and preserving the old workspace resolver while other logical windows remain during primary-manager replacement. Both review threads are resolved. The updated branch adds regression tests for both fixes. Build/Test #523 built successfully with 0 warnings/errors and passed all 74 Core tests, but its WPF integration-test step was cancelled after ~37 minutes without reporting integration-test completion; NuGet validation #151 remains in `Run tests` after >1 hour. The test helper had an unbounded dispatcher wait, so commit `756b9a9` adds a 60-second timeout to surface stuck async waits rather than hang indefinitely. Code/test commit `b10cb9fc3ec9ec54ce8ad76f42cf8cbd54f9cfb1` passed GitHub Actions Build and Test and NuGet package validation; documentation-only follow-up commits are being validated separately. No PR has been merged by the assistant. PR #8 remains open and overlaps earlier unmerged Screen Catalog host/API work; reconcile it before merging PR #10.
