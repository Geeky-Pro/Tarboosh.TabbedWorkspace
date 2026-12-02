# Current Project State

Last verified against repository files: 2026-12-03

## Overall status
<status>Early development — Foundation phase</status>

The repository and initial solution skeleton exist. Core tab management is at a minimal first iteration. Shared multi-window coordination and the browser-style WPF tab UI are not implemented yet.

## Verified repository baseline
- [x] Public GitHub repository exists.
- [x] .NET solution and project boundaries are present.
- [x] Core `WorkspaceTab` model exists.
- [x] Core `TabManager` exists with add, activate, remove, and move operations.
- [x] Initial xUnit test file exists.
- [x] WPF UI project scaffold exists.
- [x] WPF demo project scaffold exists.
- [x] Architecture overview, product scope, ADR 0001, and roadmap exist.
- [x] Windows GitHub Actions workflow file exists.
- [x] AI agent context and three focused skills are present in this directory.

## Core implementation observed
### WorkspaceTab
File: `src/Tarboosh.TabbedWorkspace/Models/WorkspaceTab.cs`
- Properties: `Id`, `Title`, `ContentKey`, `State`, `IsPinned`, `CanClose`, `HasUnsavedChanges`.
- Methods: `Rename`, `SetPinned`.
- It is a logical descriptor and does not hold a WPF visual.

### TabManager
File: `src/Tarboosh.TabbedWorkspace/TabManager.cs`
- Ordered tab collection and `ActiveTab`.
- Events: `TabAdded`, `TabRemoved`, `ActiveTabChanged`.
- Operations: `Add`, `Activate`, `Remove`, `Move`.
- Initial implementation has no cross-window coordination, close guard workflow, pin-order policy, reopen history, or explicit move/reorder event yet. Review event and mutation semantics before expanding the public API.

### Tests
File: `tests/Tarboosh.TabbedWorkspace.Tests/TabManagerTests.cs`
- Five initial xUnit test cases were previously added for add/activation, duplicate IDs, activation, active-tab removal, and reorder identity.
- Test execution has not been confirmed in this context.

## Build and CI evidence
- A Windows GitHub Actions workflow exists at `.github/workflows/dotnet.yml`.
- **Do not assume the workflow has passed.** The earlier workflow-run lookup returned no run records for the referenced workflow commit at the time it was checked.
- No verified local `dotnet restore`, `dotnet build`, or `dotnet test` result is recorded here.
- Current state: build/test/CI status is **unverified**, not passed and not failed.

## Not implemented yet
- `WorkspaceManager` and `WorkspaceWindow`.
- Shared workspace/window identity and lifecycle.
- Safe cross-window tab transfer.
- Workspace-level event contracts.
- Browser-style `TabStrip` and `TabHeader` controls.
- Theme resources and design tokens.
- Overflow, context menus, keyboard and wheel interactions.
- Close guards and asynchronous unsaved-change flow.
- Drag-and-drop UI.
- Floating windows, re-attach, cross-window merge.
- Workspace layout serialization/restoration.
- RTL/accessibility/DPI/multi-monitor validation.

## Immediate next milestone: Core Workspace Coordination
Implement a minimal, well-tested logical coordination layer before any WPF floating-window work.

Suggested sequence:
1. Inspect all current Core and test files, including project settings, before editing.
2. Define the responsibilities and invariants of `WorkspaceWindow` and `WorkspaceManager`.
3. Decide how windows are created, registered, removed, and identified.
4. Ensure every logical window owns exactly one `TabManager`.
5. Design cross-window transfer so duplicate IDs, invalid targets, and partial failures cannot silently lose or duplicate a tab.
6. Define workspace-level events only where they provide useful observable contracts.
7. Add focused unit tests for window lifecycle and transfer invariants.
8. Run Core tests/build where available and record exact outcomes.
9. Update this file, changelog, roadmap, and relevant architecture docs.

Do not start implementing WPF floating windows in this milestone.
