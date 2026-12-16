## 2026-12-16 — Modernized Complete Light and Dark Palettes

### Implemented
- Updated Light and Dark semantic colors to coordinated neutral surfaces, foregrounds, blue accents, and matching semantic status colors.
- Added accent foreground/hover/pressed and input-surface resources, with Windows system brush equivalents in High Contrast.
- Replaced hard-coded colors in the ConsumerSample company form and applied theme-aware interaction/focus states to its form and header buttons.
- Reused the danger token for tab-close and caption-close interactions, and documented the new semantic resources in ADR 0006.
- Expanded theme-token regression coverage for the new palettes.

### Validation
- ConsumerSample Debug build succeeded; all 5 `ThemeManagerTests` passed; `git diff --check` reported no whitespace errors.

## 2026-12-16 — Coordinated Caption-Button Hover Colors

### Implemented
- Replaced hard-coded and mouse-event-driven caption-button hover colors with theme tokens for normal-button hover/pressed states and close-button hover/pressed background/foreground.
- Increased the light-theme minimize/maximize hover contrast and gave the close button a light red surface with a readable dark-red glyph; preserved the existing dark close hover/pressed appearance and used system brushes for High Contrast.
- Added regression coverage for the new resource tokens across all built-in themes.

### Validation
- `Tarboosh.UI` build succeeded, and the focused caption color-token test passed.

## 2026-12-16 — Guarded ConsumerSample Window Closure

### Implemented
- Added asynchronous close guards to floating and primary hosts, using workspace-level close APIs so dirty tabs are confirmed before logical windows or native WPF windows are removed.
- A declined floating-window guard clears the pending close marker and keeps the host/tabs alive; empty-host closure is deferred while the logical close is being committed.
- Company edits are reverted only after the tab is actually closed. If a stale consumer item remains after its logical tab closes, reopening it re-adds it through the adapter and creates a fresh workspace tab.
- Fixed cascading shutdown: floating hosts allow their native WPF close to proceed when the parent has already removed their logical workspace windows, rather than starting a second close guard against a missing window.

### Validation
- ConsumerSample Debug build succeeded; focused Core close-guard tests passed (2/2); all 11 `TabbedWindowTests` and 17 `FloatingWindowManagerTests` passed.
- UI Automation verified that declining a floating close preserves its dirty company tab; confirming after transferring the dirty company tab from primary closes the host and allows a clean reopen in primary. Primary-window close was also verified for both decline and confirm paths.

## 2026-12-16 — Consumer Sample Header in Floating Hosts

### Implemented
- Extracted the ConsumerSample application menu and theme toggle into a reusable `ConsumerApplicationHeader` WPF control.
- Created a fresh header instance for each floating host so the shared menu remains visible without moving a live visual between windows.
- Routed company-screen opening to the host where the menu was selected, while preserving workspace-wide single-tab behavior and locating the owning host when the company tab is closed.
- Synchronized the theme-toggle icon across all registered hosts.
- Company view-model changes are tracked independently of the primary consumer collection, so its tab title/dirty state continue synchronizing after transfer to any floating host. The subscription is detached when the tab is finally closed, not when it moves between windows.
- Replaced the sample's text bullet with a small accent ellipse, visible only while the tab has unsaved changes.

### Validation
- ConsumerSample Debug build succeeded; both consumer samples passed the startup smoke script.
- End-to-end UI Automation dragged a tab out of the primary window and verified the floating window exposed the `ملف` menu.
- UI Automation edited company data directly in a floating host and after transferring the company tab from the primary host; the tab reported unsaved changes in both cases. Cancel and Save each cleared the unsaved status.

## 2026-12-14 — Chrome-Style TabHeader Redesign

### Implemented
- Replaced the stock activation-button visuals with a chrome-free content template and introduced a custom circular close-button template.
- The close button is collapsed when `CanClose=false`; otherwise it appears only while the header is active or hovered. The hover target receives a neutral circular background.
- Added a vector pin glyph, retained the Screen Catalog icon beside the title, and replaced the old text bullet with a persistent unsaved-state dot beside the title.
- Added active/hover surface fades, neighbor-aware inactive-tab separators (only between two inactive, unhovered tabs), and a rounded top-corner clip for the full header visual.
- Added stable theme tokens for the new header states across Light, Dark, and High Contrast. The 150 ms fade duration is zero when Windows client-area animations are disabled when the theme is applied.
- Preserved drag/reorder/tear-off event handling, insertion feedback, RTL ordering, and the TabItem automation peer. Added pinned/unsaved status to the peer's ItemStatus.
- Documented the unsaved-indicator decision and the header motion/accessibility behavior in the embedding guide.

### Validation
- WPF regression tests added for close-button visibility, active/hover separator behavior, pin/unsaved indicators, rounded clipping, and theme/reduced-motion tokens.
- Full Windows Build and Test and NuGet package validation passed on PR head `bdbdc8154cd413ca68f4f6bade27c0fbaecab0da`: 0 build warnings/errors, focused regression passed, Core 82/82 and WPF integration 103/103 with no skips. NuGet pack, metadata, local-feed consumer restore/build, and startup smoke tests passed. CI preview artifacts only; no package publishing.

## 2026-12-14 — Floating-Window Presentation Inheritance

### Implemented
- Floating hosts inherit the registered source window's FlowDirection when a tab is torn off.
- Unspecified floating Width/Height inherit only positive, measured source ActualWidth/ActualHeight values; zero/unmeasured dimensions leave factory/default sizing untouched.
- Inherited dimensions are capped independently to the work area of the monitor containing the requested tear-off position, or the source host when no position is supplied. Monitor DPI is accounted for; explicit factory dimensions remain untouched.
- Added a WPF regression for a not-yet-measured source to ensure no synthetic 1-DIP dimension is assigned.
- Deliberately do not inherit Title, MinWidth, or MinHeight: titles belong to the detached host/document identity, while minimum dimensions are host-specific and can exceed available work area.
- Added WPF regressions for RTL size/direction inheritance, LTR preservation, explicit factory dimensions, and RTL reattachment.
- Documented the inheritance and non-inheritance contract in the embedding guide.

### Validation
- Documentation wording was reviewed and corrected on the final PR head.
- Diagnosed the focused CI regression failure: the reused-tab-ID test observed the factory signal before the asynchronous resolver continuation committed SelectedContent, so it occasionally asserted against the Loading placeholder.
- Stabilized the test by pumping the WPF dispatcher until SelectedContent is the exact factory-created view, while still failing immediately on ContentResolutionFailed and retaining a 60-second timeout. The regression remains enabled; no assertion was removed or relaxed.
- Full Core/WPF suites and both GitHub Actions workflows must pass on the final PR head before merge. No merge or NuGet publishing is part of this change.

## 2026-12-14 — Close-All Ordering and Active Selection Regressions

### Implemented
- Rebased the active tab's original index by the number of removed tabs before it before applying Next/Previous replacement behavior. This selects the adjacent surviving tab after explicit close-all filtering.
- Added a boundary regression with a Recently Closed limit of one, asserting batch eviction order, the retained tab, and the tab restored by Reopen.
- Added Next and Previous close-all regressions using the A/B/C/D/E/F scenario; the expected surviving selections are E and C respectively.

### Validation
- Full Build and Test and NuGet package validation are pending for the updated PR head. No merge or package publishing is part of this change.

## 2026-12-14 — Non-Closable Tabs and Workspace Shutdown

### Implemented
- Separated explicit close-all from window/workspace shutdown. `TabManager.CloseAllAsync` now leaves tabs with `CanClose=false` open (browser-style pinned-tab behavior).
- `WorkspaceManager.CloseWindowAsync` and `CloseAllWindowsAsync` now include all tabs regardless of `CanClose`; the flag remains scoped to individual tab-close affordances and requests.
- Unsaved-change confirmation remains mandatory for every dirty tab included in shutdown, including pinned/non-closable tabs. A declined prompt leaves the workspace unchanged.
- Added Core and WPF regressions for explicit close-all, individual close prevention, clean pinned-tab shutdown, and dirty pinned-tab confirmation/decline.
- Documented the distinction in ADR 0007, README, embedding guide, and public API requirements.

### Validation
- GitHub Actions validation for this branch is pending; do not treat the PR as ready to merge until full Core/WPF tests and CI checks pass.

## 2026-12-11 — Cancellation Regression and Screen Catalog README

### Implemented
- Added a WPF regression for an already-cancelled `OpenScreenAsync` token. It verifies `Cancelled`, an unchanged workspace/tab collection, and zero state/view factory calls; coordinator and token cleanup run even if an assertion fails.
- Added a brief README Screen Catalog overview with a direct link to `docs/guides/screen-catalog.md`.

### Validation
- New pre-cancelled-open test passed (1/1); required reused-tab-ID test passed (1/1).
- Release solution build succeeded with 0 warnings/errors; Core tests passed (74/74) and WPF integration tests passed (89/89).
- NuGet local validation passed: Core/UI packages and symbols, README/nuspec dependency check, isolated local-feed consumer restore/build, and both consumer startup smoke tests. Nothing was published.
- These follow-up changes were committed and pushed as `b10cb9fc3ec9ec54ce8ad76f42cf8cbd54f9cfb1`. GitHub Actions Build and Test and NuGet package validation both passed on that exact PR head.

## 2026-12-11 — WorkspaceTab Identity for Content Resolution

### Implemented
- Track active content requests, cancellation, and per-host cache entries by `WorkspaceTab` reference identity so a delayed removal notification cannot cancel or evict a replacement that reuses the same ID.
- Made the reused-ID WPF regression reentrantly activate the replacement before the control handles the old removal notification.
- Fixed the regression's success-path assertion, which eagerly waited on its failure-only task while formatting an assertion message.

### Validation
- Targeted reused-ID WPF regression passed (1/1).
- Full WPF integration test suite passed (87/87).

## 2026-12-11 — Enforcing Workspace ScreenCatalog Identity

### Implemented
- Fixed the open PR #10 finding by keeping one `ScreenCatalog` reference for each `WorkspaceManager` resolver lifetime. Embedded and primary hosts reject a different instance and roll their dependency-property value back before changing tab-strip or resolver configuration.
- Kept same-instance registration changes supported; documented how manually composed hosts must configure a shared catalog before attaching to a workspace that already has a resolver.
- Added ADR 0013 and updated the Screen Catalog guide and architecture records.
- Added a WPF regression covering two hosts sharing a manager, rejected replacement through both host surfaces, and restoration/open lookup continuing to use the original registration. Reordered the test host setup to inject the shared catalog before attaching its manager.

### Validation
- Required reused-tab-ID regression: 1/1 passed.
- Full Release test run: 74 Core + 88 WPF tests passed, with 0 failed/skipped.
- Release solution build succeeded with 0 warnings/errors.
- Core/UI NuGet packages and symbols, nuspec/README/dependency metadata, isolated local-feed PackageReference restore/build, and both consumer startup smoke tests passed. No package was published.
- The workspace ScreenCatalog identity fix was subsequently committed and pushed to PR #10. Build and Test and NuGet package validation passed on the validated code/test commit `b10cb9fc3ec9ec54ce8ad76f42cf8cbd54f9cfb1`. The PR #10 shared-catalog review thread is still marked unresolved/outdated on GitHub; the separate PR #8 floating-factory thread remains open.

## 2026-12-08 — P0 Lifecycle and Caption Reconciliation

### Implemented
- Corrected the caption double-click integration test to expect Normal -> Maximized -> Normal; production behavior no longer minimizes on the second double-click.
- Added post-deferral reconciliation for empty floating hosts. When an async close guard or concurrent tab change ends a deferral, an empty floating host is closed unless it is in a drag hold or closing state.
- Added WPF integration reproductions for cancellation/concurrent removal, post-deferral empty-host reconciliation, and multiple primary TabbedWindow hosts sharing a WorkspaceManager.

### Ownership status
- The current injected-manager contract remains unchanged: each `TabbedWindow` creates a private `FloatingWindowManager`, and closing one primary host can close all logical windows in the supplied manager.
- Sharing a `WorkspaceManager` across multiple independent primary hosts is not yet a safe, fully owned API contract. No breaking ownership redesign was introduced; the unresolved multi-host behavior is covered by a regression test.

### Validation
- Full local Release build succeeded with zero warnings/errors.
- Core tests: 64/64 passed.
- WPF integration tests: 54/54 passed.
- Local package feed restore/build and both consumer startup smoke checks passed at the time of validation.
- GitHub Actions Build and Test run #454 at final P0 documentation HEAD succeeded: 64 Core and 54 WPF tests, 0 warnings/errors; run #453 at code HEAD 160d92f also succeeded.
- GitHub Actions NuGet package validation run #78 at final P0 documentation HEAD succeeded; run #76 at code HEAD 160d92f also succeeded.
- GitHub Actions NuGet package validation runs #76 and #78 succeeded: restore/build/test/pack/README-dependency-symbol verification/local-feed consumer/smoke check all passed.

## 2026-12-08 — Correct TabStrip and Application-Header Layout

### Implemented
- Added `ApplicationHeader`, `ApplicationHeaderTemplate`, `ApplicationToolbar`, and `ApplicationToolbarTemplate` to `TabbedWorkspace` and forwarded them through `TabbedWindow`.
- Corrected the vertical composition to TabStrip, application-owned header menu, optional toolbar, then active workspace content.
- Updated `TabbedWorkspace.ConsumerSample` to place the Arabic ERP menu inside `ApplicationHeader`, so it remains below the TabStrip and outside individual tab content.
- Floating hosts receive the TabStrip and tab content only; they do not inherit the main application's ERP header by default.

### Validation
- Full solution build succeeded with zero warnings and zero errors.
- The layout contract was added to `TabbedWindowTests` integration coverage.
- Caption double-click now has a corrected test: Normal -> Maximized -> Normal, never Minimized.

## 2026-12-08 — Consumer Company-Information Tab Demo

### Implemented
- Added a practical Arabic RTL menu scenario to `TabbedWorkspace.ConsumerSample`.
- Matched the supplied accounting shell design with an orange 50-pixel menu bar, a hamburger toggle, and an interactive `ملف` submenu.
- The `بيانات الشركة` menu action opens a dedicated company-information tab, activates an existing tab when selected again, and uses `TabKey = "company.info"` for single-instance behavior.
- Added editable company fields, save/cancel and close-tab commands, dirty-state tracking, dedicated content-template selection, screenshot-matched page header/footer, and close-confirmation integration.
- Updated floating-host content template selection so the company page can be resolved after logical tab transfer.

### Validation
- `ConsumerSample` project build succeeded.
- Full Debug solution test run passed: 64 Core tests and 51 WPF integration tests.
- The redesigned consumer project built with zero warnings and zero errors.
- Both consumer executables passed the startup smoke check.

## 2026-12-04 — Optional TabbedWindow façade

### Implemented
- Added `Tarboosh.UI.TabbedWindow` as a chromeless top-level façade that composes the public `TabbedWorkspace` control rather than duplicating tab behavior.
- The default host creates its `WorkspaceManager`, primary logical window, and floating-window factory; constructor/property injection creates a primary logical window in the supplied manager.
- Forwarded common ItemsSource, adapter, selection, template, resolver, close-guard, command, tear-off, and keyboard-shortcut properties; selection updates remain two-way without default null/-1 values clearing initial tabs.
- Guarded window close with the manager's atomic workspace close operation. A scoped floating-host cleanup deferral preserves all tabs and hosts if a close guard cancels.
- Updated the PackageReference sample and consumer documentation to demonstrate the façade.
- Added STA integration tests for standalone composition, manager injection, adapter/selection binding, floating-host tear-off/reattach, and canceled/accepted window close.
- Defined `TabbedWindow` in C# and composes `TabbedWorkspace` as its content, allowing the façade to be the root of consumer XAML; restored property forwarding with `ItemAdapter` bound before `ItemsSource`.

### Validation
- Full solution Debug build succeeded; all 64 Core tests and 50 WPF integration tests passed. NU1900 was reported because NuGet vulnerability data was unreachable.
- Packed both libraries to a temporary local feed, restored and built the PackageReference sample with zero warnings/errors, and ran the Debug startup smoke check; both consumer windows were detected.
- The GitHub Actions package-validation workflow has not yet run.

## 2026-12-04 — MVVM Selection and Deselecting Tabs

### Implemented
- Changed `SelectedItem` to represent the active consumer object through `ItemAdapter` and introduced `SelectedTab` for the logical `WorkspaceTab`.
- Kept the default adapter behavior compatible with imperative usage, where the source item is the `WorkspaceTab` itself.
- Added `TabManager.ClearActiveTab`; setting `SelectedItem`/`SelectedTab` to null or `SelectedIndex` to -1 clears active selection without closing tabs.
- Updated the ConsumerSample and documentation to bind both consumer and logical selection separately; added Core and WPF regression coverage.

### Validation
- Full solution Debug tests passed: 64 Core tests and 47 WPF integration tests; NU1900 warnings reported unreachable NuGet vulnerability data.
- Full solution build succeeded.
- Repacked both libraries to a temporary local feed, restored and built the PackageReference sample, and ran the Debug startup smoke check; both main windows were detected.
- GitHub Actions has not yet run for these changes.

## 2026-12-04 — Consumer Sample Theme Startup and Smoke Validation

### Implemented
- Replaced the ConsumerSample's missing theme pack URI with `ThemeManager.ApplyTheme` during application initialization; the PackageReference sample now uses the same public theme setup.
- Added a Windows PowerShell smoke check that launches both consumer samples and verifies each expected main window is created.
- Wired the smoke check into the NuGet package-validation workflow after the samples are built.
- Corrected the root README adapter binding order and the architecture overview's persistence implementation status.
- Reconciled current-state claims about TabKey duplicate policies, runtime themes/localization, and local-feed consumer validation.

### Validation
- `dotnet build Tarboosh.TabbedWorkspace.sln --configuration Release --no-restore` succeeded; NuGet emitted NU1900 because the vulnerability-data service was unreachable.
- WPF integration tests passed 45/45.
- Packed both libraries to a temporary local feed, restored/built the PackageReference sample, and ran `scripts/smoke-test-consumer-samples.ps1 -Configuration Release`; both sample main windows were detected.
- The updated GitHub Actions workflow has not yet run.

## 2026-12-04 — Tab Header Template and Container Customization

### Implemented
- Exposed `ItemTemplate` and `ItemTemplateSelector` on `TabbedWorkspace`, `TabStrip`, and the built-in `TabHeader`.
- Added `ItemContainerStyle` for styling the built-in `TabHeader` container.
- Moved the default title presentation to an implicit `WorkspaceTab` data template.
- Kept activation, close, pin/unsaved indicators, context menu, drag/reorder, and drop-preview behavior inside the built-in header container; custom templates replace only the header content.
- Updated the embedding guide and added an integration test for public template/selector/style binding propagation.

### Validation
- Windows CI run #47249625030 passed Restore, Build, and Test: 40 Core unit tests and 26 WPF integration tests; 0 build warnings and 0 errors.
- https://github.com/Geeky-Pro/Tarboosh.TabbedWorkspace/actions/runs/47249625030
- Follow-up Windows CI run #47249968151 passed with 40 Core unit tests and 27 WPF integration tests; build reported 0 warnings and 0 errors.
- https://github.com/Geeky-Pro/Tarboosh.TabbedWorkspace/actions/runs/47249968151

## 2026-12-04 — Consumer Sample Adapter Binding Order

### Corrected
- Declared the sample's `ItemAdapter` binding before `ItemsSource`, so initial collection reconciliation uses the consumer-item adapter rather than the default `WorkspaceTab`-only adapter.
- Updated the embedding guide example to use the same binding order.

### Validation
- Reproduced the original startup exception under the debugger: four `DocumentTabViewModel` items reached the bridge while `WorkspaceTabItemAdapter` was active, despite the consumer adapter being available on the window view model.
- After the correction, the debugger confirmed `DelegateWorkspaceTabItemAdapter<DocumentTabViewModel>` was active at initial reconciliation and the sample exited normally with code 0.
- Consumer sample build succeeded; all 9 `TabbedWorkspaceItemsSourceTests` passed.

## 2026-12-04 — Consumer ItemsSource Adapter Foundation

### Implemented
- Added public `IWorkspaceTabItemAdapter`, a default `WorkspaceTabItemAdapter`, and `DelegateWorkspaceTabItemAdapter<TItem>` so application view models can map to Core tabs without inheriting from a library base class.
- Added a WPF-side ItemsSource bridge that requires a mutable `IList` and `INotifyCollectionChanged` source (including `ObservableCollection<T>`).
- Synchronized source Add/Remove/Move/Replace/Reset operations into the existing `TabManager`, and mirrored manager/UI tab additions, removals, and reorder operations back to the consumer collection.
- Added optional adapter `UpdateTab` handling for consumer `INotifyPropertyChanged` changes, with explicit event unsubscription.
- Rejected invalid pinned ordering and blocked external collection removals for dirty or non-closable tabs; rejected changes restore the consumer item and raise `ItemsSourceSynchronizationFailed`.
- Exposed `ConfirmUnsavedChangesAsync` and `CloseTabAsync` on `TabbedWorkspace` so host close confirmation runs through the existing Core close guard.
- Expanded the embedding guide and added integration coverage for collection changes, custom view-model mapping, metadata updates, dirty close protection, reset, replacement, and event cleanup.

### Ownership contract
- The application retains ownership of the collection instance. The bridge does not replace or dispose it.
- The bridge mutates the consumer collection only to reflect workspace UI/Core operations; applications may also mutate the collection directly.
- Dirty or non-closable items must be closed through the workspace close workflow rather than removed directly from the collection.

### Validation
- Windows CI run #47248630646 passed Restore, Build, and Test: 40 Core unit tests and 25 WPF integration tests; 0 build warnings and 0 errors.
- https://github.com/Geeky-Pro/Tarboosh.TabbedWorkspace/actions/runs/47248630646
- No local Windows WPF build/test is claimed; validation was performed by the Windows GitHub Actions runner.

### Remaining work
- Header templates/selectors and item-container customization.
- A standalone consumer-style MVVM sample.
- Async content resolution and per-host view lifetime contracts.

## 2026-12-04 — Embeddable TabbedWorkspace API Prototype

### Implemented
- Added the first public `TabbedWorkspace` WPF UserControl as an embeddable composition façade over the existing `TabStrip`.
- Exposed dependency properties for the logical `TabManager`, two-way `SelectedItem`/`SelectedIndex`, active content `ContentTemplate`/`ContentTemplateSelector`, workspace window identity, floating-window coordination, tear-off, and host shortcuts.
- Active content is presented from `WorkspaceTab.State`; no WPF view or visual was added to Core.
- Added STA integration tests for manager-to-selection synchronization and selection changes through both selection properties.

### Scope and limitations
- This is a thin public API prototype; it does not yet implement generic consumer `ItemsSource` adaptation or collection ownership semantics.
- Header templates/selectors, content resolver/lifetime contracts, optional `TabbedWindow`, and full MVVM consumer sample remain future work.
- Existing `TabStrip` and Core APIs remain intact.

### Validation
- Windows CI run #47244736911 passed Restore, Build, and Test for commit `c0eef025f92024050ea268c761b1b36586ca46f0`: 40 Core unit tests and 17 WPF integration tests passed; build reported 0 warnings and 0 errors.
- No local Windows WPF build/test is claimed; validation was performed by the Windows GitHub Actions runner.

## 2026-12-04 — Public API Productization Kickoff

### Added
- Added `docs/specifications/product-requirements-and-public-api.md` as the product requirements and consumer-facing API baseline for the reusable WPF library.
- Added ADR-0004 defining an embeddable `TabbedWorkspace` control as the primary public entry point, with an optional `TabbedWindow` façade.
- Defined the consumer-owned ItemsSource adapter boundary while retaining the existing Core `TabManager` as the lifecycle source of truth.
- Defined requirements for identity/TabKey, content resolution and retention, asynchronous close orchestration, DynamicResource theming, RTL/localization/accessibility, JSON layout persistence, and NuGet release gates.
- Updated project context, decision index, and roadmap to reflect productization phases.

### Architecture constraints
- Do not force consumer view models to inherit from a library base class.
- Do not silently take ownership of consumer-bound collections.
- Do not transfer or reparent live WPF visuals between windows.
- Keep business document data out of persistence.
- Do not alter licensing as part of productization.

### Validation
- Inspected repository instructions, current state, ADRs, roadmap, and existing Core/WPF API on `main`.
- Documentation-only change; no source implementation or tests were changed.
- No build or test was run for this documentation kickoff.

## 2026-12-04 — Owner Validation of Live Tab Drag and RTL Interaction

### Validated
- The project owner tested the latest Windows Demo build after the pointer-tracked drag, floating-host movement, cross-window preview/merge, overflow auto-scroll, and RTL interaction work, and reported that the experience looked good.
- This records successful owner-side manual validation of the live tab-drag milestone. It does not claim mixed-DPI or multi-monitor validation.
- Windows CI run #191 passed Restore, Build, and Test: 40 Core unit tests and 15 WPF integration tests passed with 0 build warnings and 0 build errors.
- https://github.com/Geeky-Pro/Tarboosh.TabbedWorkspace/actions/runs/47017877944

### Remaining work
- Validate floating-window behavior across monitors with different DPI scales.
- Finish manual checks for chromeless caption hit testing, resize borders, window commands, accessibility, and performance.
- Design versioned workspace layout persistence.

## 2026-12-03 — Pointer-tracked Live Tab Drag Engine

### Implemented
- Added a WPF-only `TabDragSession` that takes over the left-button gesture after the Windows drag threshold, using mouse capture instead of the blocking OLE drag loop for workspace-managed TabStrips.
- Kept local reorder in the same session and committed the logical reorder only on mouse release.
- When the pointer leaves the source tab-strip surface, the dragged tab is transferred to a new floating host immediately; the host follows the pointer while preserving the pointer offset inside the tab header.
- Added live target discovery across registered workspace hosts. Existing tab headers show the insertion marker, and empty tab-strip space shows a strip preview.
- Made the floating drag host translucent while a valid destination preview is active so the target feedback remains visible beneath it.
- A valid release commits the move; releasing outside a valid target leaves the tab in its floating host.
- Escape, lost mouse capture, and source-strip unload trigger rollback.
- Added reference-counted drag holds so an otherwise-empty floating source host remains alive until rollback/commit. Live drag hosts are not owned by the source host, preventing the source's later auto-close from closing the detached window.
- Added integration coverage for holding an empty floating source, restoring its tab, and closing it after the hold is released.
- Added a dispatcher-timer-driven horizontal auto-scroll while the pointer remains near the visible tab-strip edges; insertion feedback is recalculated after each scroll step.

### Validation
- Windows CI run #187 passed Restore, Build, and Test: 40 Core unit tests and 15 WPF integration tests passed; build reported 0 warnings and 0 errors.
- https://github.com/Geeky-Pro/Tarboosh.TabbedWorkspace/actions/runs/47017249003
- Windows CI run #190 passed with 40 Core unit tests and 15 WPF integration tests; build reported 0 warnings and 0 errors.
- https://github.com/Geeky-Pro/Tarboosh.TabbedWorkspace/actions/runs/47017685401

### Remaining work
- Manually validate live capture, active/inactive tab dragging, cross-window preview, cancellation, and mixed-DPI monitor transitions in the Windows Demo.

## 2026-12-03 — RTL Browser Tab Strip Foundation

### Implemented
- Moved the Demo's window commands to the physical left edge and configured its primary and floating hosts for RTL.
- Made the reusable TabStrip inherit its host's FlowDirection while keeping the overflow control on the strip's physical left edge.
- Moved New Tab into the horizontal tab sequence so it sits immediately to the left of the RTL tab group.
- Right-aligned tab titles and changed the logical before/after hit-test so insertion feedback follows right-to-left visual order.
- Reversed mouse-wheel tab navigation for RTL while preserving Ctrl+Tab logical sequence.
- Fixed caption dragging to ignore clicks originating anywhere inside a Button, not only when the original source itself is a Button.
- Added STA integration tests for RTL tab order, New Tab placement, and close-button placement.

### Validation
- Windows CI run #177 passed Restore, Build, and Test: 40 Core unit tests and 13 WPF integration tests passed; build reported 0 warnings and 0 errors.
- https://github.com/Geeky-Pro/Tarboosh.TabbedWorkspace/actions/runs/47015631013
- Manual visual ordering and interaction validation in the Windows demo is still required.

### Remaining work
- Implement live pointer-tracked drag, floating-window movement, cross-window merge preview, and safe cancellation.
- Complete RTL validation for overflow scrolling, pinned/unpinned insertion, and keyboard accessibility.

## 2026-12-03 — Cursor-relative Placement Manual Validation and CI Test Precision

### Validated
- The project owner manually tested the corrected tear-off flow on Windows and confirmed that a floating window opens at the cursor drop location.
- GitHub Actions run #172 completed Restore and Build successfully; all 40 Core tests and 10 of 11 WPF integration tests passed.

### Corrected
- The remaining integration-test failure was an exact floating-point comparison (`640.5` expected, `641` actual), caused by WPF rounding the window coordinate to a whole device-independent pixel.
- Changed the position assertion to allow at most 0.5 DIP difference, matching the observed WPF rounding behavior without masking a meaningful placement offset.

### Validation
- A new Windows CI run is required to verify the adjusted assertion.
- Multi-monitor and mixed-DPI placement remain separate manual validation items.

## 2026-12-03 — Fix Cursor Position P/Invoke Accessibility

### Corrected
- Moved the `GetCursorPos` P/Invoke declaration from a private nested helper to `TabStrip` itself. The caller can now access the declaration without violating C# accessibility rules.
- Kept the physical-screen-pixel to WPF-DIP conversion and the fallback through `PointToScreen`.

### Validation
- Source correction committed; Windows CI and manual runtime validation are pending.
- The previously reported local behavior is not marked resolved until the corrected build is tested.

## 2026-12-03 — Cursor-relative Floating Window Placement

### Implemented
- Floating windows now use the actual desktop cursor position at the end of a tear-off drag instead of relying on a stale WPF-relative pointer coordinate.
- Converted Win32 physical screen pixels to WPF device-independent coordinates before assigning the floating window's Left and Top, preventing DPI scaling from shifting its initial position.
- Documented the coordinate contract on FloatingWindowManager.TearOffTab.
- Added an STA integration test confirming that a supplied screen position is applied to the new floating host.

### Validation
- Source and test changes are committed to `feature/chromeless-tabbed-window`.
- Windows CI and manual validation are pending.

### Remaining limitations
- Validate actual cursor placement when dragging left, right, above, and below the source window, especially across monitors with different DPI scales.

## 2026-12-03 — Chromeless Window Foundation and Floating Re-attach Fix

### Implemented
- Added reusable `ChromelessWindow` based on WPF `WindowChrome`, with a custom caption region and resize border support.
- Added reusable `WindowChromeControls` for minimize, maximize/restore, and close.
- Updated the Demo main window so the browser-style `TabStrip` occupies the top caption row instead of sitting below a conventional title bar.
- Updated floating hosts to use the same chromeless window frame and integrated tab caption row.
- Updated floating-host lifecycle to match browser behavior: the host closes automatically when its final tab is closed or transferred to another window; it remains open while at least one tab remains.
- Added STA integration coverage for last-tab close, last-tab re-attach, and preserving a host while other tabs remain.
- Released mouse capture before starting a drag gesture to address inconsistent dragging when a tab's child button owns capture, including the active tab scenario.

### Validation
- Source and test changes are committed to `feature/chromeless-tabbed-window`.
- GitHub Actions run #153 completed successfully (Windows Restore, Build, and Test): https://github.com/Geeky-Pro/Tarboosh.TabbedWorkspace/actions/runs/47002527511.
- Manual validation is still required on Windows for active-tab tear-off, caption hit testing, resize, maximize/restore, and floating-window re-attach.

### Remaining limitations
- WindowChrome hit testing and DPI/multi-monitor behavior have not yet been manually validated.
- Cross-window merge still requires dropping onto an existing tab header; empty-strip drop targets remain outstanding.

# Project Changelog

## 2026-12-03 — Initial Floating Window Lifecycle
### Implemented
- Added WPF-only `FloatingWindowManager` that maps logical workspace window IDs to WPF Window hosts; Core remains WPF-independent.
- Added host registration and a host factory for creating a new WPF presentation for each logical workspace window.
- Dragging a tab outside its source host window creates a new logical workspace window, transfers the tab through `WorkspaceManager.TransferTab`, positions the floating host at the pointer's screen location, and activates it.
- Floating windows are owned by their source WPF host when the source is visible.
- Added logical drag payloads (WorkspaceManager reference + source window ID + tab ID); no WPF visual is carried in the payload.
- Dropping a tab on a tab header in another window transfers the same logical tab instance/state and respects pinned-first insertion rules.
- Closing a floating window reattaches its tabs to the primary workspace; close is cancelled if a destination identity conflict prevents a safe transfer.
- Main demo now uses one shared WorkspaceManager and creates a distinct WPF host/content view for each floating logical window.
- Preserved standalone TabStrip local reorder when no floating manager is configured.

### Validation
- GitHub Actions run #130 passed: 40 Core unit tests and 6 WPF integration tests.
- https://github.com/Geeky-Pro/Tarboosh.TabbedWorkspace/actions/runs/46993335898
- Owner-window assignment and analyzer-warning cleanup also passed Windows CI run #132 (40 Core tests + 6 WPF integration tests; no analyzer warnings): https://github.com/Geeky-Pro/Tarboosh.TabbedWorkspace/actions/runs/46993690810
- Manual floating-window interaction and multi-monitor validation remain outstanding.

### Current limitations
- Cross-window merge currently targets an existing tab header; dropping onto empty strip space is not yet supported.
- Dropping onto empty tab-strip space is not yet supported; cross-window drop currently targets an existing tab header.
- Workspace-wide tab ID uniqueness is not yet enforced.


## 2026-12-03 — WPF UI Integration Tests
### Implemented
- Enabled WPF references in the Windows-targeted IntegrationTests project.
- Added an STA test-thread helper so WPF controls could be instantiated safely in tests.
- Added integration coverage for TabHeader active-state tracking and drop-target initialization.
- Added integration coverage for TabStrip collection synchronization, close, and reopen behavior.
- The IntegrationTests project now runs real tests instead of an empty placeholder.

### Validation
- GitHub Actions run #114 completed successfully: 40 Core unit tests and 3 WPF integration tests passed on Windows.
- https://github.com/Geeky-Pro/Tarboosh.TabbedWorkspace/actions/runs/46989877990


## 2026-12-03 — Drag-to-Reorder Tabs
### Implemented
- Added system-threshold drag initiation to TabHeader; the close button is excluded as a drag origin.
- Added native WPF drag/drop using the logical tab ID as the drag payload; Core remains independent of WPF.
- Added before/after insertion feedback on tab headers.
- Validated insertion targets against the current tab collection and pinned/unpinned boundary before allowing a drop.
- Reordered tabs through the existing `TabManager.Move` API, preserving tab identity and active state.
- A cancelled drag or invalid drop leaves the collection unchanged.
- Added no new packages.

### Validation
- GitHub Actions run #106 completed successfully (Windows Restore, Build, and Test; 40 Core unit tests): https://github.com/Geeky-Pro/Tarboosh.TabbedWorkspace/actions/runs/46989222062
- The WPF IntegrationTests project currently has no discovered test cases; manual drag/drop validation in a Windows desktop runtime remains required.


## 2026-12-03 — Recently Closed Tabs and Reopen
### Implemented
- Added bounded recently closed tab history to Core `TabManager` (default limit: 10; set `RecentlyClosedLimit` to zero to disable).
- Added `RecentlyClosedTabs` and `ReopenLastClosed()`; reopening preserves the original logical tab instance/state and restores its prior index where possible.
- Preserved pinned-first ordering when reopening tabs.
- Invalidated stale history entries when a new tab reuses a closed tab ID.
- A confirmed dirty-tab close now clears the unsaved-change flag before the tab enters recently closed history.
- Added `Ctrl+Shift+T` and an Overflow menu action to reopen the most recently closed tab, including when the workspace currently has no open tabs.
- Added Core tests for identity, ordering, dirty-close behavior, bounded history, disabling history, ID reuse, and pinned ordering.

### Validation
- GitHub Actions run #95 completed successfully (Windows Restore, Build, and Test; 40 Core unit tests): https://github.com/Geeky-Pro/Tarboosh.TabbedWorkspace/actions/runs/46988571777
- Manual keyboard/focus validation in a Windows WPF runtime remains outstanding.

## 2026-12-03 — Host-Window Keyboard Shortcuts
### Implemented
- Routed Ctrl+Tab, Ctrl+Shift+Tab, Ctrl+W, Ctrl+T, and Ctrl+1…Ctrl+9 through the host Window preview-key event, so shortcuts work while focus is anywhere inside the host window rather than only within the TabStrip.
- Added numpad digit support for tab selection.
- Added `TabStrip.EnableWindowShortcuts` (enabled by default) so hosts can opt out.
- Attached and detached the window-level handler with the control's Loaded/Unloaded lifecycle.
- Marked Ctrl+W handled before awaiting the asynchronous close guard to prevent the key from leaking to other controls.

### Validation
- GitHub Actions run #90 completed successfully (Windows Restore, Build, and Test): https://github.com/Geeky-Pro/Tarboosh.TabbedWorkspace/actions/runs/46988141334
- The IntegrationTests project was aligned to the existing xUnit v2/VSTest setup after CI exposed an incompatible xUnit v3 Microsoft.Testing.Platform reference.
- Manual keyboard/focus validation in a Windows WPF runtime remains outstanding.



## 2026-12-03 — Asynchronous Close Guards
### Implemented
- Added `TabManager.CloseAsync` with optional host-provided asynchronous confirmation for tabs with unsaved changes.
- Added cancellation support and revalidation after awaiting the confirmation callback.
- Prevented direct `TabManager.Remove` from bypassing CanClose and unsaved-change protection.
- Routed TabHeader close requests and Ctrl+W through the asynchronous close workflow.
- Added a host callback to TabStrip and a CloseFailed event for close callback exceptions.
- Updated the Demo with a sample dirty tab and a Yes/No discard confirmation.
- Added tests for clean close, missing guard, accepted/declined confirmation, revalidation, and direct-removal protection.

### Validation
- GitHub Actions run #82 completed successfully (Windows Build and Test): https://github.com/Geeky-Pro/Tarboosh.TabbedWorkspace/actions/runs/46985203594

## 2026-12-03 — Tab Ordering and Navigation
### Implemented
- Added pinned-first ordering to TabManager.
- Added TabOrderChanged notifications so WPF collections mirror logical tab ordering.
- Added pinned insertion validation for Add and cross-window transfer.
- Added transfer prevalidation before source detachment to prevent invalid pinned-index requests from losing a tab.
- Added Core enforcement of CanClose during tab removal.
- Added Ctrl+Tab, Ctrl+Shift+Tab, Ctrl+W, Ctrl+T, Ctrl+1…Ctrl+9 shortcuts while focus is within TabStrip.
- Added mouse-wheel tab switching over TabStrip.
- Added tests for pinned ordering, pinned transfer placement, invalid transfer safety, and close protection.

### Validation
- GitHub Actions run #67 completed successfully (Windows Build and Test): https://github.com/Geeky-Pro/Tarboosh.TabbedWorkspace/actions/runs/46984326804

## 2026-12-03 — Reusable Browser Tab Headers and Interaction
### Implemented
- Added reusable WPF `TabHeader` with active and hover states.
- Extracted tab presentation from the TabStrip item template.
- Added per-tab context menu actions: Activate, Pin/Unpin, and Close.
- Added an overflow menu that lists all tabs and activates the selected entry.
- Added active-tab synchronization through the logical TabManager.
- Updated `WorkspaceTab` to implement `INotifyPropertyChanged` for title, pin state, closeability, and unsaved-change state.
- Added unit tests for tab property notifications.
- Kept all WPF visuals in Tarboosh.UI; the Core model remains free of WPF references.

## 2026-12-03 — Browser-style UI Foundation
### Implemented
- Added Light and Dark design-token resource dictionaries and runtime theme switching.
- Added reusable TabStrip backed by TabManager.
- Added activation, close, pin/modified indicators, and New Tab request event.
- Connected the Demo host to the UI control and theme switching.
- Fixed malformed XAML reported by CI.

### Verification
- GitHub Actions run #38 completed successfully (Build and Test).

## 2026-12-03 — Core Workspace Coordination
### Implemented
- Added `WorkspaceWindow` as a logical, non-WPF window container with its own `TabManager`.
- Added `WorkspaceManager` to create, activate, and remove logical windows.
- Added cross-window `TransferTab` with pre-validation, preserved tab object/state identity, destination insertion, and a workspace-level transfer event.
- Added transfer-specific internal mutation primitives so both collections are updated before collection observers are notified.
- Updated `TabManager` add/remove notification ordering so observers see final active-tab state.
- Added unit tests for window lifecycle, transfer success/failure, insertion validation, event state, and observer exceptions.

### Behavior decisions
- Window IDs are unique within one workspace; generated IDs use GUIDs.
- Removing a non-empty window is rejected. Removing the final empty window is allowed and leaves an empty workspace.
- Same-window transfers return false; use `TabManager.Move` for reordering.
- Tab IDs are unique within each `TabManager`; transfer rejects an ID already present in the destination.
- Transfer commits both tab collections before publishing events. Observer exceptions propagate, but the completed transfer remains committed.

## Changelog maintenance
For each future implementation task, add date, changed files/features, decisions/deviations, exact validation commands and outcomes, and remaining limitations.


## 2026-12-03 — Empty tab-strip drop target
- Added a drop surface across the tab-strip scroll viewport so cross-window tabs can be dropped into blank space and appended to the matching pinned/unpinned group.
- Existing tab-header drops continue to support precise insertion positioning.

## 2026-12-04 — Standalone Consumer MVVM Sample

### Implemented
- Added `samples/TabbedWorkspace.ConsumerSample`, a standalone WPF consumer application in the solution.
- Demonstrated an application-owned `ObservableCollection<DocumentTabViewModel>` with `DelegateWorkspaceTabItemAdapter<TItem>`, without requiring view-model inheritance from the library.
- Demonstrated two-way selection, custom header and active-content templates, adapter-driven title/dirty-state synchronization, collection additions, and host-provided unsaved-close confirmation.
- Added sample run instructions to the repository README and embedding guide.
- The sample intentionally uses project references while NuGet package IDs and package compatibility are still being finalized; it consumes the public control/adapter surface and does not use `TabStrip` internals.

### Validation
- Windows CI run #47253278560 passed Restore, Build, and Test for commit `1675f1bb649cee52279525accca448f223f28c8e`. The consumer sample compiled as part of the solution; 40 Core unit tests and 27 WPF integration tests passed, with 0 build warnings and 0 errors. See https://github.com/Geeky-Pro/Tarboosh.TabbedWorkspace/actions/runs/47253278560.


## 2026-12-04 — Async Content Resolver and Host Lifetime

### Implemented
- Added WPF-layer `IWorkspaceContentResolver`, `WorkspaceContentRequest`, and `WorkspaceContentResolution` contracts. Core remains independent of WPF.
- Added explicit consumer-owned versus host-owned result semantics; host-owned `IDisposable` / `IAsyncDisposable` objects are released on deactivation (when uncached), tab removal, host unload, resolver changes, and manager replacement.
- Added `WorkspaceContentCachePolicy.None` and opt-in per-control `PerHost` caching. A tab moved to another logical window is resolved by the destination host; live visuals are never transferred.
- Added cancellation/version validation for in-flight resolutions, loading/error content and optional templates, plus `ContentResolutionFailed` and `ContentDisposalFailed` events.
- Preserved the previous behavior when no resolver is configured: `SelectedContent` presents `WorkspaceTab.State`.
- Added ADR-0005 and updated the public API specification and embedding guide.
- Added integration tests for per-host caching, host-owned disposal, and resolver failure reporting.

### Validation
- An early test run (#47254275577) exposed an event-subscription ordering issue in the failure test; the test was corrected to subscribe before activating the manager. This was fixed before the passing run below.
- Windows CI run #47254732293 passed Restore, Build, and Test for commit `2c9445a2da2bce12244225a668245d2298eb9a48`: 40 Core unit tests and 30 WPF integration tests passed; 0 build warnings and 0 errors. Added a deterministic test proving activation cancels the previous resolver request and a late host-owned result is disposed rather than displayed. https://github.com/Geeky-Pro/Tarboosh.TabbedWorkspace/actions/runs/47254732293

### Remaining hardening
- Add deterministic delayed-resolution/cancellation tests for cross-window transfer and further dispatcher/async-disposal lifecycle edge cases.
- Validate async disposal, dispatcher affinity, and host unload/reload behavior under real WPF windows.


### Follow-up validation — Host dispatcher exposure
- Added the owning WPF `Dispatcher` to `WorkspaceContentRequest` and documented dispatcher affinity for resolvers that create WPF visuals after asynchronous work.
- Windows CI run #47255565898 passed Restore, Build, and Test for commit `af9d28f657385b4dcdca4329e8a5e7dbd36772d6`: 40 Core unit tests and 30 WPF integration tests passed; 0 build warnings and 0 errors. https://github.com/Geeky-Pro/Tarboosh.TabbedWorkspace/actions/runs/47255565898


## 2026-12-04 — Restore Browser-Style Consumer Sample Window

### Corrected
- Replaced the consumer sample's ordinary WPF `Window` and oversized dark application header with the existing `ChromelessWindow` host, matching the original browser-style reference experience.
- Tabs now occupy the window caption row, with reusable minimize/maximize/close controls at the leading edge. The tab strip remains horizontal and supports the sample's existing MVVM collection, header/content templates, and close confirmation.
- Added opt-in `TabbedWorkspace.ShowWindowChromeControls` (default false), so the reusable control can compose caption commands for chromeless hosts without forcing that window style on normal WPF applications.
- Applied the shared Light theme dictionary in the consumer sample and aligned content colors with workspace design tokens.
- Updated the sample README, embedding guide, and repository README. Added a WPF integration test for the optional caption-control API.

### Validation
- Windows CI run #47259987968 passed Restore, Build, and Test for commit `dc32115887263f2e46eadbc0e7b7189b4c26069a`: 40 Core unit tests and 31 WPF integration tests passed; 0 build warnings and 0 errors. https://github.com/Geeky-Pro/Tarboosh.TabbedWorkspace/actions/runs/47259987968
- This validates compilation and the optional caption-control API test. The consumer sample still needs a manual launch on Windows to visually verify the full window layout and drag interactions.


## 2026-12-04 — Enable Workspace Drag in Consumer Sample

### Corrected
- The consumer sample previously supplied only a standalone `TabManager` to `TabbedWorkspace`. Because the live `TabDragSession` path requires a shared `FloatingWindowManager` and a registered logical workspace-window ID, the sample could not enter the browser-style drag workflow.
- Rebased the sample's primary tab manager on a `WorkspaceManager`-owned logical window and registered its `ChromelessWindow` as the primary host.
- Wired `WorkspaceWindowId` and the shared `FloatingWindowManager` into the primary public control.
- Added floating chromeless hosts that also compose the public `TabbedWorkspace` control and resolve the transferred logical tab's retained state; no live WPF visual is moved between windows.
- Kept the consumer-owned primary `ObservableCollection` adapter and documented why floating hosts do not attach a competing ItemsSource collection.

### Validation status
- Source and documentation changes are committed. Windows CI is running for the latest sample wiring; no build/test success is claimed until that run completes.
- Manual testing of reorder, tear-off, re-attach, and cross-window merge remains required on Windows.


## 2026-12-04 — Single-Tab Floating Window Drag and Duplicate New Tab Fixes

### Corrected
- When a floating workspace window contains exactly one tab, dragging that tab outside its strip now moves the existing floating window with the pointer instead of creating a second floating host. Dropping into another participating window transfers the logical tab; releasing the drag hold then closes the empty source window.
- Floating windows with multiple tabs retain the existing behavior: only the dragged tab is detached into a new floating host.
- Removed the duplicate `NewTabRequested` XAML hookup from the consumer sample. The event remains subscribed once in `MainWindow.xaml.cs`, preventing a single click from adding two documents.

### Validation
- Added an integration test for the single-tab floating-host decision, including primary-window and multi-tab exclusions.
- Windows GitHub Actions run #295 passed Restore, Build, and Test for commit `9a15d1f7beb511407c761fa4fbdc98f2f8e110ae`; see https://github.com/Geeky-Pro/Tarboosh.TabbedWorkspace/actions/runs/47263542351. The owner still needs to manually validate whole-window pointer movement and the single-add UI behavior in the running sample.


## 2026-12-04 — Resolver Lifecycle Regression Coverage and Empty Content State

### Added
- Added a dedicated empty-workspace presentation contract to `TabbedWorkspace`: `EmptyContent` and `EmptyContentTemplate`, distinct from active, loading, and error content. The default empty message is “No tab selected.”
- Added deterministic WPF integration coverage for closing a tab while its resolver is pending and for transferring a tab between hosts while source resolution is pending. Late host-owned results must be disposed and must never replace destination content.
- Documented empty/loading/error presentation in the embedding guide and public API requirements.

### Validation
- Windows CI run #302 passed Restore, Build, and Test for commit `3f3444a77151bdc5da7b41bbd6ace4c3bd2d091a`; see https://github.com/Geeky-Pro/Tarboosh.TabbedWorkspace/actions/runs/47264956660. The subsequent documentation-only commits were not part of this code-validation run.


## 2026-12-04 — Design Tokens, Theme Modes, and Arabic/English Localization

### Added
- Published semantic `Workspace.*` resource tokens for surfaces, text, borders, accent/focus/semantic status colors, tab geometry, and header sizing.
- Added `WorkspaceTheme.System`, `HighContrast`, and `Custom` support alongside Light/Dark. System mode honors High Contrast and otherwise selects a palette based on the system window color.
- Added `ThemeManager.ApplyCustomTheme` to layer consumer token overrides over a built-in base theme.
- Added `WorkspaceLanguage.English` and `Arabic` with independently switchable built-in strings through `LocalizationManager.ApplyLanguage`.
- Updated tab headers, context menus, tab-strip commands, window commands, and default empty/loading/error content to use localized resources when supplied, retaining English fallbacks.
- Added deterministic WPF integration tests for theme replacement, custom overrides, High Contrast resources, and language switching.

### Validation
- Windows CI run #338 passed Restore, Build, and Test for commit `d7d8ae74d12f4e1b8f8a9408ac0c3bb34ddf0491`. The final run is at https://github.com/Geeky-Pro/Tarboosh.TabbedWorkspace/actions/runs/47266626519.


## 2026-12-04 — Workspace Identity and Atomic Lifecycle

### Added
- Added `WorkspaceTab.TabKey` as logical identity distinct from instance `Id`; it defaults to `Id` to preserve existing behavior.
- Added `WorkspaceManager.OpenTab` with typed outcomes and `DuplicatePolicy`: `AllowMultiple`, `ActivateExisting`, and `RejectDuplicate`. Restrictive duplicate policies are also honored for cross-window transfers.
- Added configurable `TabManager.ActiveTabRemovalBehavior`: `Next`, `Previous`, `First`, `MostRecentlyUsed`, and `None`.
- Added atomic `TabManager.CloseAllAsync`, `WorkspaceManager.CloseWindowAsync`, and `WorkspaceManager.CloseAllWindowsAsync` using snapshot, asynchronous guard, revalidation, commit, and notification phases.
- Observer exceptions during batch close are aggregated after committed state changes; they do not interrupt the logical commit.
- Added Core tests for duplicate policy behavior, TabKey identity, all active-tab fallback modes, close guard cancellation/decline, revalidation, and workspace-wide atomic shutdown.

### Validation
- Windows CI run #352 passed Restore, Build, and Test for commit `e0e7b6123d4be5a144a1bf72b4f9fc89226b5e9e`: 53 Core tests and 38 WPF integration tests passed, with 0 build warnings and 0 errors. See https://github.com/Geeky-Pro/Tarboosh.TabbedWorkspace/actions/runs/47267329516.


## 2026-12-04 — Versioned Layout Persistence and Window Placement

### Added
- Added Core layout DTOs and schema v1 serializer/validator for logical windows, active selection, tab instance IDs, TabKeys, ContentKeys, titles, pinned/closable state, and optional window placement.
- Added restore with an optional consumer tab factory so applications can rehydrate their own state; `WorkspaceTab.State`, business data, and WPF visuals are never serialized.
- Added `WorkspaceLayoutFileStore` with same-directory temporary writes, previous-layout `.bak` copy, structured load status, and recovery from a valid backup when the primary file is missing or malformed.
- Added `WorkspaceWindowPlacementTracker` and integrated it with primary/floating hosts to capture and restore DIP bounds and maximized state, with an off-screen fallback to the primary work area.
- Added Core round-trip/schema/backup recovery tests and WPF placement restore/tracking tests.

### Remaining
- Debounced autosave, schema migration handlers, missing-content resolver placeholders, and full mixed-DPI/multi-monitor manual validation remain open.

### Validation
- Windows CI run #375 passed Restore, Build, and Test for commit `92a003008452c2fac711e471ea56724977907f12`: 58 Core tests and 40 WPF integration tests, 0 build warnings and 0 errors. See https://github.com/Geeky-Pro/Tarboosh.TabbedWorkspace/actions/runs/47268412417.


## 2026-12-04 — Debounced Layout Autosave

### Added
- Added `WorkspaceLayoutAutoSave` to observe window add/remove/activation, tab add/remove/activation/order, tab title/pinned/closable metadata, and WPF window placement changes.
- Added configurable debounce delay, immutable JSON snapshot capture on the mutation thread, background atomic persistence, `FlushAsync`, async disposal/cancellation, and `Saved`/`SaveFailed` events.
- Hardened backup preservation: saving while the primary layout is malformed or uses an unsupported schema no longer overwrites the last known-good `.bak` file.
- Added tests for debounced coalescing, explicit flush, cancellation on disposal, tab metadata updates, and preserving a valid backup when the primary is corrupt.

### Validation
- Windows CI run #391 passed Restore, Build, and Test for commit `50d613c3071eb6fd78aef660bf54b865c920e627`: 60 Core tests and 40 WPF integration tests, 0 build warnings and 0 errors. See https://github.com/Geeky-Pro/Tarboosh.TabbedWorkspace/actions/runs/47269140331.


## 2026-12-04 — Initial UI Automation Support

### Added
- Added `TabStripAutomationPeer` exposing the horizontal strip as a UI Automation Tab control.
- Added `TabHeaderAutomationPeer` exposing each tab as an invokable TabItem whose accessible name follows the tab title.
- Added tests for tab and tab-strip roles, accessible names, and activation through the Invoke pattern.
- Documented the initial automation contract and remaining selection/keyboard/screen-reader work.

### Validation
- Windows CI run #404 passed Restore, Build, and Test: 60 Core tests and 42 WPF integration tests, 0 build warnings and 0 errors. See https://github.com/Geeky-Pro/Tarboosh.TabbedWorkspace/actions/runs/47269632844.


## 2026-12-04 — Workspace-Wide Tab Lifecycle Events

### Added
- Added workspace-level `TabOpened`, `TabClosed`, `TabActivated`, and `TabOrderChanged` event forwarding, carrying the logical window and tab context.
- Preserved existing window lifecycle and transfer events; forwarding subscriptions are detached when a window is removed or all windows are closed.
- Added tests for event forwarding across tabs/windows, transfer behavior, and event subscription cleanup.

### Validation
- Windows CI run #414 passed Restore, Build, and Test for commit `4521f7c2c3781c2fee12d908c5ddbed42754b692`: 63 Core tests and 42 WPF integration tests, 0 build warnings and 0 errors. See https://github.com/Geeky-Pro/Tarboosh.TabbedWorkspace/actions/runs/47270098429.


## 2026-12-04 — NuGet Preview Package Validation

### Added
- Added package metadata for `Tarboosh.TabbedWorkspace` (`net10.0`) and `Tarboosh.UI` (`net10.0-windows`) at `0.1.0-preview.1`, including repository metadata, tags/descriptions, XML documentation, README inclusion, and `.snupkg` generation.
- Added Windows package-validation workflow: restore, build, test, pack both packages, verify both symbol packages and README inclusion, verify `Tarboosh.UI` declares its Core dependency, and upload artifacts.
- Rewrote README for the current productization preview and linked the embedding guide and package validation workflow.
- The workflow deliberately does not publish to NuGet.org and adds no publishing credentials or license files.

### Validation
- NuGet package validation run #14 passed for commit `85b0ddde53b1d0ff2e5f31a6cfa44141f311765a`: 63 Core tests, 42 WPF integration tests, 0 build warnings/errors; both `.nupkg` and `.snupkg` packages were created and metadata checks passed. See https://github.com/Geeky-Pro/Tarboosh.TabbedWorkspace/actions/runs/47270779805.


### Package-reference consumer smoke test follow-up
- Added `samples/TabbedWorkspace.PackageConsumerSample`, intentionally outside the solution so normal project-reference development builds do not require published packages.
- Extended the Windows pack workflow to create a local feed from the freshly packed `.nupkg` files, restore the sample using only that feed, and build the sample against the actual NuGet package contents.
- Latest NuGet package validation run #41 passed the local-feed restore and package-reference consumer build for commit `3d437acdc484f96d330b0f5a732af4ca5c67269a`: https://github.com/Geeky-Pro/Tarboosh.TabbedWorkspace/actions/runs/47271364777.

## 2026-12-09 — Screen Catalog API Design Approved

### Documentation
- Marked the Screen Catalog public API design as approved for implementation following the accepted ADR 0012 review.
- Updated the current-state roadmap to sequence ADR 0011 ownership enforcement before the G1/G5 Core lifecycle work and the UI-layer Screen Catalog implementation.
- Recorded that G1/G5 must be re-audited against current source and tests before implementation; design documentation is not implementation evidence.
- Submitted these documentation-only alignment changes for owner review in PR #4; no merge or runtime implementation is included in this milestone.

### Validation
- Documentation and branch comparison were inspected through GitHub. No build or test run is claimed for this documentation-only change.

## 2026-12-09 — ADR 0011 Single-Primary Enforcement

### Implemented
- Added UI-layer primary ownership reservation keyed by `WorkspaceManager`, preventing separate `FloatingWindowManager` instances from registering competing primary hosts.
- Made `TabbedWindow` reserve ownership before creating its logical primary window, avoiding orphan logical windows when an injected manager is already owned.
- Made manager replacement reserve the destination workspace before shutting down the current coordinator.
- Made failed shutdown retryable: when a tab-transfer observer throws during reattachment, the coordinator resets its shutdown-in-progress flag and retains primary ownership until a retry completes.
- Replaced the multiple-primary lifecycle reproduction with contract tests for direct registration, constructor injection, dependency-property injection, shutdown failure/retry, and ownership release/reuse after successful shutdown.
- Kept all enforcement in `Tarboosh.UI`; Core remains independent of WPF.

### Validation
- Earlier validation passed: Windows Build/Test run #461 (64 Core + 57 WPF tests, 0 build warnings/errors) and NuGet package validation run #94 (solution build/tests, Core/WPF packing, package metadata, local-feed consumer restore/build, startup smoke test, artifact upload).
- The latest pre-reconciliation PR #5 head was validated by [Build and Test #464](https://github.com/Geeky-Pro/Tarboosh.TabbedWorkspace/actions/runs/48429910364): 64 Core tests + 58 WPF integration tests passed, 0 warnings/errors.
- [NuGet package validation #97](https://github.com/Geeky-Pro/Tarboosh.TabbedWorkspace/actions/runs/48429910292) passed solution build/tests, Core/WPF pack, package metadata checks, local-feed PackageReference consumer restore/build, consumer startup smoke test, and artifact upload.
- These runs validate the prior PR #5 head, not the documentation-reconciliation commit. Fresh CI is required on the updated head before merge.

## 2026-12-10 — Screen Catalog Core Prerequisites (G1/G5)

### Implemented
- Added factory-based `WorkspaceManager.OpenTab` with per-call duplicate-policy override, duplicate checks before factory invocation, exact `TabKey` validation, and no workspace mutation when the factory throws or returns a mismatched key.
- Added recently-closed lifecycle notifications to `TabManager` and `WorkspaceManager`, including immutable affected-tab snapshots and explicit reasons for eviction, clear, reopen, and tab-ID reuse invalidation.
- Added `ClearRecentlyClosed()`; limit reductions and disabling history report every released history entry.
- Deferred close-all eviction notifications until after the tab collection commit; guaranteed reopen and ID-reuse notifications after their committed mutations.
- Invalidated matching recently-closed entries when a tab is transferred into a destination window with the same tab ID, and published the notification after destination insertion.
- Documented the factory open and recently-closed lifecycle contracts in the embedding guide.
- Added focused Core tests for factory call counts, per-call policy behavior, factory failures, history eviction/clear/reopen/ID reuse, close-all event ordering, and workspace event forwarding/unsubscription.

### Validation
- Implementation is on `feature/screencatalog-core-g1-g5`, now targeting `main` after PR #5 merged.
- The previous PR #6 head passed Windows Build and Test #468 (73 Core tests + 58 WPF integration tests; 0 build warnings/errors) and NuGet package validation #101, including local-feed consumer restore/build and startup smoke test.
- Those runs predate retargeting and documentation reconciliation; fresh CI is required on the reconciled PR head.


## 2026-12-11 — Screen Catalog API Definitions (Phase 3)

### Implemented
- Started independent branch `feature/screen-catalog-api` from the merged `main` baseline (`a8f9be4187fd753001bc72dd12c60ae04e8e4d93`).
- Added `ScreenCatalog` as an application-level definitions registry; it stores no tab, view, or document-state instances.
- Added ordinal/case-sensitive `ScreenKey` and `ContentKey` value types. `ContentKey` defaults to the screen key and is unique across registrations.
- Added `ScreenRegistration`, typed/untyped registration builders, typed title/tab-key/state/view delegates, and a per-host `ScreenContentContext`.
- Added shareable `ScreenIcon` descriptors for `ImageSource`, resource keys, and `DataTemplate`.
- Added `ScreenStateOwnership`, `ScreenRestoreContext`, and the `ScreenOpenResult` / `ScreenOpenStatus` outcome vocabulary.
- Added focused WPF integration tests and `docs/guides/screen-catalog.md`.

### Scope boundary
- This commit implements the registration/identity API foundation only. `OpenScreenAsync`, catalog resolver and host wiring, lifetime tracking, default header icon rendering, and restore orchestration remain subsequent implementation work.

### Validation
- The main merge baseline passed Build and Test #473 on merge commit `a8f9be4`.
- NuGet package validation #103 passed on the exact PR #6 head `8f709239` before merge. The package workflow is not configured for `push` on `main`.
- [Build and Test #487](https://github.com/Geeky-Pro/Tarboosh.TabbedWorkspace/actions/runs/48657355200) passed on commit `0e89cd03e8caeaec091d98ae32551939e9066537`: 74 Core tests and 69 WPF integration tests passed, with 0 warnings and 0 errors.
- [NuGet package validation #117](https://github.com/Geeky-Pro/Tarboosh.TabbedWorkspace/actions/runs/48657355305) passed on the same commit: both packages packed, metadata/dependency checks passed, the PackageReference consumer sample restored and built against a local feed, its startup smoke test passed, and artifacts uploaded.
- Validation ran on GitHub's Windows CI; no local Windows build/test was run in this environment.


## 2026-12-11 — Typed Screen Registration Null-Parameter Correction

- Fixed singleton detection to use registration metadata (ParametersType) rather than the runtime parameter value.
- Typed registrations remain parameterized for null/omitted parameters: a configured tab-key selector receives null, otherwise a fresh unique tab key is used, and the workspace duplicate policy remains in effect unless explicitly overridden by the registration.
- Parameterless registrations retain their screen-key identity and default ActivateExisting behavior.
- Added a focused WPF integration regression test for typed-null and parameterless behavior.
- Updated the Screen Catalog guide to clarify that registration kind—not parameter nullability—defines screen identity semantics.
- [Build and Test #494](https://github.com/Geeky-Pro/Tarboosh.TabbedWorkspace/actions/runs/48658738744) passed on head `ec45327ad9c59f8793165444033594e25a17b9dc`: 74 Core tests + 70 WPF integration tests passed; 0 warnings/errors.
- [NuGet package validation #124](https://github.com/Geeky-Pro/Tarboosh.TabbedWorkspace/actions/runs/48658738785) passed on the same head, including Core/WPF packing, metadata/dependency checks, local-feed PackageReference consumer restore/build, startup smoke test, and artifact upload.

## 2026-12-11 — Screen Catalog Phase 4: State Ownership & Lifecycle Tracking

- Started branch feature/screen-state-lifecycle from merged PR #7 main commit 3ae19912243fe6f61fdc2d7c935c78ce59100737.
- Added source-based effective ownership resolution: StateFactory/RestoreState => Library; caller parameters adopted as state => Consumer; explicit registration ownership wins.
- Added the internal per-workspace ScreenStateLifetimeTracker, which reconciles exact tab instances against all open windows and Recently Closed histories using existing G5 notifications.
- Reopen preserves the existing state/ownership association; cross-window transfer is not treated as final close; history eviction/clear and window removal release final references.
- Added reference counting for a state object shared by multiple tracked tabs and weak ownership/disposal markers to avoid retaining disposed objects.
- Added ScreenCatalogDiagnostic and a non-throwing ScreenCatalog.Diagnostic event for state disposal failures; async disposal is preferred and failure is isolated.
- Added focused WPF integration tests for source inference, explicit overrides, reopen, transfer, history eviction, window removal/workspace shutdown, shared references, and disposal failures.
- [Build and Test #499](https://github.com/Geeky-Pro/Tarboosh.TabbedWorkspace/actions/runs/48664132460) passed on branch head `48a00ca74212b852ba84d76e9cc9a47151bbdfed`: 74 Core tests + 79 WPF integration tests; 0 failed/skipped; 0 build warnings/errors.
- [NuGet package validation #128](https://github.com/Geeky-Pro/Tarboosh.TabbedWorkspace/actions/runs/48664132493) passed on the same head: Core/WPF packages, metadata/dependency verification, PackageReference consumer restore/build, both consumer startup smoke tests, and artifact upload.
- PR #9 remains open and unmerged; the following state/changelog commit only records this validation evidence and does not change source or tests.


## 2026-12-11 — Screen Catalog Phase 5: Restore Pipeline & Host Integration

### Implemented
- Started independent branch `feature/screen-restore-host-integration` from `main` at `bca7a818fb9a3c8c05faf294d05c0fa11fc1585f`, after verifying PR #9 was merged.
- Added default catalogs and `OpenScreenAsync` to both `TabbedWorkspace` and `TabbedWindow`; added explicit shared-catalog injection and ensured floating hosts inherit the primary workspace catalog.
- Added one workspace-scoped `CatalogContentResolver` per `WorkspaceManager`, with tab-ID-to-registration bindings, per-host inner-resolver delegation, and a definitions-only shared `ScreenCatalog`.
- Connected StateFactory/parameter state creation and persisted-tab RestoreState reconstruction to the Phase 4 lifetime tracker.
- Added per-tab restore single-flight under a workspace lifetime token. Host cancellation only stops that host's wait; final-window removal cancels the workspace lifetime; late results are discarded and never written to tab state.
- Preserved reopen semantics: Recently Closed tabs keep their registration binding and state and do not rerun StateFactory or RestoreState.
- Kept post-commit view/restore failures in the content-resolution error presentation and diagnostics; a committed screen open is never returned as Failed due to later content creation.
- Added default TabHeader icon rendering with dynamic resource support and full consumer-template precedence.
- Added WPF integration tests for atomic open/duplicate activation, post-commit failure, new-open vs persisted restore, cross-host single-flight, independent host cancellation, Recently Closed reopen, restore failure diagnostics, shutdown late-result disposal/exactly-once disposal, tab-ID reuse, primary-manager replacement with remaining logical windows, floating catalog inheritance, and dynamic icon updates.
- Addressed two Codex P2 findings: exact `WorkspaceTab` identity is now checked for tab-ID registration/restore operation reuse, and primary-manager replacement no longer shuts down the old workspace resolver while other logical windows remain. Both review threads were resolved.

### Validation
- Source, test, and documentation changes are on the independent Phase 5 branch.
- PR #10 is open at https://github.com/Geeky-Pro/Tarboosh.TabbedWorkspace/pull/10. Initial Build/Test #512 and NuGet validation #140 passed on code/test head `b55cdd9`; after the Codex review fixes and new regression tests, Build/Test #523 built cleanly and passed all 74 Core tests but was cancelled while the WPF integration-test step was still running; NuGet #151 remains in its test step. Added a 60-second dispatcher wait timeout in `PumpUntil` (commit `756b9a9`) to prevent indefinite test hangs and surface a diagnostic. Fresh validation after this guard is pending. No PR has been merged by the assistant.
