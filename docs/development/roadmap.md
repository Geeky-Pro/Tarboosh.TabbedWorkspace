# Development Roadmap

## Phase 1 — Foundation and Core coordination
- [x] Create solution and project boundaries.
- [x] Establish core tab model and manager.
- [x] Add initial unit tests.
- [x] Add logical WorkspaceWindow and WorkspaceManager.
- [x] Add cross-window logical tab transfer and focused unit tests.
- [x] Verify Core build and tests in .NET 10 CI.

## Phase 2 — Browser-style UI
- [x] Define Light and Dark design-token resource dictionaries.
- [x] Add runtime theme switching.
- [x] Implement reusable TabStrip backed by TabManager.
- [x] Extract reusable TabHeader control.
- [x] Add active and hover visual states.
- [x] Add tab activation and close actions.
- [x] Add per-tab Activate, Pin/Unpin, and Close context menu.
- [x] Add overflow menu for tab selection.
- [x] Add observable tab presentation properties and unit tests.
- [x] Wire the demo host to the reusable tab strip.
- [ ] Validate RTL, keyboard accessibility, and visual behavior on Windows.

## Phase 3 — Tab lifecycle and interaction
- [ ] Close guards and unsaved-change confirmation workflow.
- [ ] Pinned-first ordering and pin constraints.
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
