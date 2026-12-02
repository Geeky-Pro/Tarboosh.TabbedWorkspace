# Current Project State

Last reviewed against repository changes: 2026-12-03

## Overall status
Early development — Core coordination implementation added; validation pending.

## Verified implementation
- [x] .NET solution and project boundaries.
- [x] Core `WorkspaceTab` logical descriptor.
- [x] Per-window `TabManager` with add, activate, remove, and reorder.
- [x] Logical `WorkspaceWindow` with stable ID and one `TabManager`.
- [x] `WorkspaceManager` window creation, activation, and removal.
- [x] Cross-window `TransferTab` with pre-validation and tab instance/state preservation.
- [x] Workspace-level `TabTransferred` event.
- [x] Unit tests for window lifecycle and transfer success/failure/event behavior.
- [x] Agent context and focused engineering skills.
- [x] WPF UI and Demo scaffolds, architecture docs, product scope, ADR 0001, roadmap, and Windows CI workflow.

## Core API snapshot
### WorkspaceWindow
- `Id`: stable logical identity.
- `TabManager`: tabs owned by this logical window.
- It is not a WPF `Window` and holds no visual references.

### WorkspaceManager
- `Windows`, `ActiveWindow`.
- `CreateWindow(string? id = null, bool activate = true)`.
- `ActivateWindow(string windowId)`.
- `RemoveWindow(string windowId)`: only succeeds for empty windows; the workspace may become empty.
- `TransferTab(sourceWindowId, destinationWindowId, tabId, destinationIndex?, activate)`.
- Events: `WindowAdded`, `WindowRemoved`, `ActiveWindowChanged`, `TabTransferred`.

### Transfer semantics
- Same-window transfer returns false; use `TabManager.Move`.
- Missing source/destination/tab and duplicate destination tab ID return false.
- Invalid destination index throws before source mutation.
- The same `WorkspaceTab` instance moves, preserving its state.
- Both tab collections are updated before observer notifications. Observer exceptions propagate, but the completed transfer is not rolled back.
- Tab IDs are currently unique within each `TabManager`; workspace-wide uniqueness is not enforced.

## Tests and validation
- Added `WorkspaceManagerTests.cs` for lifecycle, transfer, validation, event, and observer-exception cases.
- Existing `TabManagerTests.cs` remains.
- **No build or test execution result has been verified.** CI status is also unverified.

## Not implemented
- Workspace-wide tab ID registry.
- Close guards and asynchronous unsaved-change workflow.
- Pin-order policy and reopen history.
- Browser-style WPF controls, themes, overflow, menus, keyboard/wheel behavior.
- Drag-and-drop UI.
- Floating WPF windows, re-attach, and merge UI.
- Workspace layout serialization/restoration.
- RTL/accessibility/DPI/multi-monitor validation.

## Next actions
1. Run Core build and tests with .NET 10 and fix any issues.
2. Review whether workspace-wide tab identity and event contracts need stronger guarantees before UI integration.
3. Update docs based on validation evidence.
4. Proceed to Browser-style UI foundations only after Core validation.
5. Keep floating-window implementation deferred until later interaction phases.

Do not claim build, test, or CI success without directly observing a successful result.
