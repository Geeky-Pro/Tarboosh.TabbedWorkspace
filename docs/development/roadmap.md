# Development Roadmap

## Phase 1 — Foundation and Core coordination
- [x] Create solution and project boundaries.
- [x] Establish core tab model and manager.
- [x] Add initial unit tests.
- [x] Add logical WorkspaceWindow and WorkspaceManager.
- [x] Add cross-window logical tab transfer and focused unit tests.
- [x] Verify Core build and tests in .NET 10 CI (run #22).

## Phase 2 — Browser-style UI
- [x] Define Light and Dark design-token resource dictionaries.
- [x] Add runtime theme switching.
- [x] Implement reusable TabStrip backed by TabManager.
- [x] Add tab activation, close action, pinned/modified indicators, and New Tab event.
- [x] Wire the demo host to the reusable tab strip.
- [ ] Refine active, inactive, hover, and disabled visual states.
- [ ] Implement TabHeader and NewTabButton as independently reusable controls where useful.
- [ ] Add overflow menu and tab context menu.
- [ ] Validate RTL and accessibility behavior.

## Phase 3 — Tab lifecycle and interaction
- [ ] Close guards and unsaved-change workflow.
- [ ] Pin/unpin commands and ordering constraints.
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
