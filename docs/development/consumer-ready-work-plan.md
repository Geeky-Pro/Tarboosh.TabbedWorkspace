# Consumer-Ready Work Plan

**Review date:** 2026-12-04  
**Reviewed branch/head:** `feature/public-api-productization` / `13691a6`  
**Status update:** 2026-12-09 — the Phase 1 `TabbedWindow` façade is implemented and P0-validated (branch HEAD `fbe1f3a`; 64 Core and 54 WPF tests green in GitHub CI); single-primary workspace ownership is decided in ADR 0011. Sections below are annotated where the 2026-12-04 snapshot no longer applies.
**Goal:** Make Tarboosh.TabbedWorkspace straightforward to consume from an independent WPF .NET 10 business application, with a browser-like tabbed top-level window as an optional convenience API.

## Assessment snapshot

The repository already has a substantial foundation: a WPF-independent Core workspace engine, an embeddable `TabbedWorkspace` control, consumer collection adapters, asynchronous content resolution and ownership rules, floating windows and cross-window transfer, logical layout persistence, theme/localization support, initial UI Automation peers, preview NuGet packaging, a project-reference consumer sample, and a package-reference smoke-test project.

Local validation during this review succeeded: the full solution build passed; Core tests passed **63/63** and WPF integration tests passed **45/45**. The package-reference sample is outside the solution and was not part of those test runs. These results do not replace interactive launch, accessibility, DPI, or release-workflow validation.

### Confirmed blocker — resolved locally

The ConsumerSample no longer merges the nonexistent `/Tarboosh.UI;component/Themes/Light.xaml` resource. Both consumer applications now apply the built-in Light theme through `ThemeManager` after loading their application resources and before creating the main window. The Windows smoke script launched both applications and observed their expected main windows. The package-validation workflow now runs this check after building both samples, and its CI runs have since passed (see the validation evidence in `.agents/CURRENT_STATE.md`).

### Consumer experience gap — resolved by Phase 1 (2026-12-09)

At review time the public product entry point was only the embeddable `TabbedWorkspace` control, and consumers who wanted a ready-made browser-style top-level window had to compose `ChromelessWindow`, the control, `WorkspaceManager`, `FloatingWindowManager`, primary-host registration, and floating-host creation themselves. The `TabbedWindow` façade recorded as optional-by-composition in ADR-0004 is now implemented (standalone manager or injected `WorkspaceManager`, application-owned header/toolbar regions), so this gap is closed for the preview. What remains is exercising the façade from the package-reference sample against the local feed (Phase 5) and the public command/event review (Phase 2).

### Public-contract questions to settle before stable release

- Resolved by owner decision: `SelectedItem` represents the consumer item returned by `ItemAdapter`; new `SelectedTab` represents the logical `WorkspaceTab`. The default adapter continues to return the tab, preserving basic imperative usage.
- Resolved by owner decision and implemented: setting `SelectedItem`/`SelectedTab` to `null` or `SelectedIndex` to `-1` clears active selection without closing tabs; the empty-workspace presentation is shown.
- `ItemsSource` intentionally requires a mutable non-generic `IList` and `INotifyCollectionChanged`; keep this limitation explicit or decide on a broader supported source contract.
- The current `ICommand` hooks cover New Tab, Reopen Last Closed, and Close All Tabs; the rest of the tab/window action surface is not yet a unified command contract.
- Resolved by owner decision (ADR 0011, 2026-12-09): a `WorkspaceManager` is owned by exactly one primary host plus its floating hosts; injecting one manager into multiple independent primaries is out of contract. Remaining work is enforcement (fail-fast guard and contract tests), not the decision.

### Documentation and release mismatches

- `.agents/CURRENT_STATE.md` claims about `TabKey`, duplicate policies, themes, and local-feed consumer validation have been reconciled; broader product-scope and release documentation still needs a consistency pass.
- `LICENSE` contains an MIT license, while project context and package guidance still say the license decision is pending; package metadata does not yet declare a license expression. Confirm owner intent and reconcile before publishing.
- The README Quick Start binding order and architecture overview persistence status have been aligned with the implementation.

## Prioritized delivery phases

### Phase 0 — Restore a reliable baseline (P0)

1. Fixed both sample App startup paths to apply `ThemeManager` instead of referencing an unavailable theme dictionary.
2. Added `scripts/smoke-test-consumer-samples.ps1`, wired it into the Windows package-validation workflow, and verified both expected windows locally; workflow CI execution remains pending.
3. Aligned the README Quick Start binding order with the adapter-first sample and embedding guide.
4. Corrected the architecture overview persistence status; full current-state, roadmap, product-scope, and package/license reconciliation remains.

**Exit criteria:** The ConsumerSample and PackageConsumerSample both launched successfully under the local Windows smoke check, and that check is now wired into CI. Passing CI runs are recorded in `.agents/CURRENT_STATE.md`; the documentation consistency pass was applied on 2026-12-09 (CURRENT_STATE, PROJECT_CONTEXT, and this plan). License reconciliation remains outstanding.

### Phase 1 — Freeze the consumer API and add the optional window façade (P1)

1. [x] Keep `TabbedWorkspace` as the canonical embeddable control and add `TabbedWindow` only as a composition façade.
2. [x] Define standalone and injected `WorkspaceManager` behavior, primary logical-window ownership, the floating-host factory, and the façade's `TabManager` access without changing logical-only transfers.
3. [x] Preserve adapter-backed consumer `SelectedItem` and logical `SelectedTab`; the default adapter continues to map a `WorkspaceTab` to itself.
4. [x] Preserve null/-1 selection clearing without closing tabs and document the empty-state behavior.
5. [x] Document consumer collection ownership, supported collection interfaces, adapter failures, and Dispatcher-thread requirements.

**Exit criteria:** Met for the initial façade: a WPF consumer can create a top-level host without wiring private `TabStrip` details; existing shells retain the embeddable control; integration coverage verifies binding, manager injection, atomic close cancellation, and floating-host lifecycle.

**P0 follow-up:** post-deferral empty-host reconciliation and concurrent/canceled close coverage are implemented and verified by local Release tests plus GitHub package validation run #76.

### Phase 2 — Complete common browser-style workflows (P2)

1. Review the intended public command/event contract: New Tab, close active, close others/to the right, pin/unpin, reopen, close all, and relevant window actions. Reuse existing Core operations rather than duplicating behavior in controls.
2. Define `CanExecute` refresh and callback failure/cancellation semantics; ensure asynchronous close operations never partially mutate collections.
3. Add missing consumer-facing customization for command buttons, context menus, and window-caption actions without requiring replacement of the built-in interactive tab container.
4. Consider badges/progress only after the stable tab metadata and template contracts are established.

**Exit criteria:** Each supported action is reachable by mouse and keyboard, has documented command/event behavior, respects dirty/non-closable guards, and is covered for success, cancellation, reentrancy, and callback failure.

### Phase 3 — Connect persistence to the consumer host (P3)

1. Core already provides schema-v1 capture/restore, a file store with backup recovery, debounced autosave, and WPF placement tracking. Integrate these coherently with the top-level host lifecycle rather than building another persistence engine.
2. Add version migration infrastructure/tests before consumers depend on saved layouts across releases.
3. Add recoverable placeholders and diagnostics for missing or unresolvable `ContentKey` values so one unavailable application screen does not prevent the rest of a layout from restoring.
4. Document consumer tab rehydration, save/restore timing, close/shutdown, and unavailable-monitor behavior.

**Exit criteria:** A sample can save, restart, and restore logical tabs/windows and placement; state is rehydrated only by consumer factories; unknown schema and missing content are reported/recovered without serializing business state or live visuals.

### Phase 4 — WPF reliability, accessibility, and performance (P4)

1. Complete UI Automation selection-item semantics and keyboard-only/focus behavior; manually test with a screen reader and high-contrast settings.
2. Validate LTR/RTL overflow and drag interactions, 100–200% scaling, mixed-DPI monitor transitions, disconnected-monitor recovery, caption resizing/hit testing, and activation behavior.
3. Add deterministic resolver tests for dispatcher shutdown, async disposal ordering, exactly-once disposal, and host unload/reload.
4. Profile tab switching, drag, and large tab counts; verify event unsubscription and memory cleanup.

**Exit criteria:** Automated regressions pass, manual validation evidence is recorded for Windows-only interactions, and no known accessibility, DPI, or lifetime blockers remain for the declared support scope.

### Phase 5 — Stable package readiness (P5)

1. Reconcile the existing MIT `LICENSE` with owner intent and package license metadata; do not change licensing without explicit owner approval.
2. Review public API/XML documentation, remove or narrow blanket missing-member warning suppression, and add SourceLink/symbol-package verification and API compatibility checks.
3. Expand `TabbedWorkspace.PackageConsumerSample` so it uses the intended adapter, selection, commands, theme, content, and optional `TabbedWindow` surface against the generated local feed.
4. Require clean Windows restore/build/test/pack and package-consumer validation; add release notes and migration guidance.
5. Keep publishing opt-in and separate from validation until the owner approves package destinations and release credentials.

**Exit criteria:** Both packages install from a local feed in a clean external WPF app; package metadata, license, XML docs, symbols, and compatibility checks are verified; owner approves version and publishing workflow.

## Deletion and refactoring guidance

No broad deletion is recommended based on this review. Keep the Core/UI split, low-level `TabStrip`, embeddable control, `ChromelessWindow`, reference Demo, project-reference ConsumerSample, and package-reference smoke-test project: they serve distinct architectural or validation roles. Remove or replace only the stale `Themes/Light.xaml` reference unless a real packaged theme dictionary is intentionally restored. Consider deduplicating forwarded command properties only after the public control contract is settled and with regression tests.

## Recommended sequence

The Phase 0 startup fixes and Phase 1 façade are implemented and P0-validated in CI. The next consumer-readiness steps are: enforce the ADR 0011 single-primary contract (fail-fast guard plus contract tests), exercise `TabbedWindow` from the package-reference sample and run the updated Windows package-validation workflow, and complete the Phase 2 public command/event review; then continue lifecycle, persistence, accessibility, and release gates on the stable public host/API.
