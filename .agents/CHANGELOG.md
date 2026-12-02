# Project Changelog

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

### Verification
- Source and test files were added/updated in GitHub.
- Tests have not yet been executed. Build/test/CI status remains unverified.

## 2026-12-03 — Repository foundation and agent context
- Added the .NET solution and project boundaries for Core, WPF UI, Demo, and tests.
- Added initial `WorkspaceTab`, `TabManager`, xUnit tests, architecture docs, ADR 0001, roadmap, and Windows CI workflow.
- Added root `AGENTS.md` and `.agents/` project context and focused skills.
- Build, unit-test, and CI success were not verified.

## Changelog maintenance
For each future implementation task, add date, changed files/features, decisions/deviations, exact validation commands and outcomes, and remaining limitations.
