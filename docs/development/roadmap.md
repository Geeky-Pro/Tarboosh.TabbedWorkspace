# Development Roadmap

## Phase 1 — Foundation and Core coordination
- [x] Create solution and project boundaries.
- [x] Establish core tab model and manager.
- [x] Add initial unit tests.
- [x] Add logical WorkspaceWindow and WorkspaceManager.
- [x] Add cross-window logical tab transfer and focused unit tests.
- [ ] Verify build and tests in .NET 10 CI.
- [ ] Review workspace-wide identity and event contracts.

## Phase 2 — Browser-style UI
- [ ] Define design tokens and theme resources.
- [ ] Implement TabStrip, TabHeader, and NewTabButton.
- [ ] Implement active, inactive, hover, pinned, and modified states.
- [ ] Add overflow and context menus.

## Phase 3 — Tab lifecycle and interaction
- [ ] Close guards and unsaved-change workflow.
- [ ] Pin/unpin constraints and ordering.
- [ ] Reopen recently closed tabs.
- [ ] Keyboard shortcuts and mouse-wheel navigation.

## Phase 4 — Drag and drop
- [ ] Drag threshold and pointer feedback.
- [ ] Reorder and insertion indicator.
- [ ] Cancellation and failure recovery.

## Phase 5 — Floating windows
- [ ] Tear-off and floating host lifecycle.
- [ ] Re-attach and cross-window merge.
- [ ] Empty-window cleanup.
- [ ] Multi-monitor and DPI validation.

## Phase 6 — Persistence and hardening
- [ ] Versioned workspace layout serialization.
- [ ] Restore windows, tab order, and active tabs.
- [ ] RTL, accessibility, memory, and performance testing.
- [ ] Documentation and release packaging.
