---
name: wpf-workspace-core
description: Design and implement the framework-independent Core domain for Tarboosh.TabbedWorkspace, including tabs, logical workspace windows, lifecycle, events, and cross-window transfers.
---

# WPF Workspace Core Skill

Use this skill for changes under `src/Tarboosh.TabbedWorkspace` and its unit tests.

## Before coding
- Read root `AGENTS.md`, `.agents/PROJECT_CONTEXT.md`, and `.agents/CURRENT_STATE.md`.
- Inspect the current source and tests; treat the code, not a proposed design, as the implementation truth.
- Keep the Core target at `net10.0` and free of WPF references.

## Domain rules
- A `WorkspaceTab` is a logical descriptor: stable ID, title, content key, and state. It is not a view.
- A logical `WorkspaceWindow` represents a workspace container, not a WPF `Window`.
- Each logical workspace window owns one `TabManager`.
- A `WorkspaceManager` coordinates logical windows and cross-window operations.
- Do not place `System.Windows`, `Window`, `FrameworkElement`, `DispatcherObject`, or visual-tree types in Core.
- Keep ownership clear: a tab must belong to at most one logical window at a time.
- Define behavior for empty windows, active-tab changes, duplicate IDs, missing tabs, invalid indices, and removal of the final window.
- Cross-window transfer must avoid lost/duplicated tabs. Validate the destination and all preconditions before mutating source state; consider rollback or a single internal transfer operation.
- Avoid global mutable state and hidden static registries unless an ADR justifies them.

## API and event design
- Prefer explicit return values for expected failures; use exceptions for invalid arguments or violated preconditions consistently.
- Events should describe completed state transitions and provide enough context to identify source, destination, and affected tab.
- Avoid raising contradictory or duplicate events during a single transfer.
- Do not expose mutable internal collections. Preserve read-only views.
- Be careful with event reentrancy: decide whether handlers may mutate the manager during notification.
- Keep methods cohesive; do not build speculative abstractions for future floating UI.

## Testing
Add tests for:
- Creating and registering logical windows.
- Unique window IDs and tab IDs according to the chosen scope.
- Adding/removing windows and active-window selection.
- Tab transfer success and source/destination ordering.
- Missing source tab, invalid target, duplicate destination tab, and same-window transfer.
- Event ordering and exactly-once notifications.
- Invariants after failure: no lost or duplicated tabs.
- Empty workspace and final-window behavior.

Use deterministic tests without WPF runtime dependencies. Run `dotnet test` for the Core test project or solution where possible and report the exact outcome.
