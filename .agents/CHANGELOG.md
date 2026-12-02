# Project Changelog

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

### Behavior notes
- Pin/Unpin currently toggles the tab's pinned state and visual indicator; pinned-first ordering remains future work.
- Tabs with `CanClose == false` cannot be closed through the header close button or context menu.
- Unsaved-change state is indicated visually; confirmation/close guards are not yet implemented.

### Validation
- Earlier browser UI foundation CI run #38 succeeded: https://github.com/Geeky-Pro/Tarboosh.TabbedWorkspace/actions/runs/46982637927
- CI for this latest interaction increment is pending verification.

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
