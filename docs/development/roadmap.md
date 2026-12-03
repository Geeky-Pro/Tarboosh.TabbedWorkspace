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
- [x] Implement reusable TabStrip and TabHeader controls.
- [x] Add active and hover visual states.
- [x] Add tab activation and close actions.
- [x] Add per-tab Activate, Pin/Unpin, and Close context menu.
- [x] Add overflow menu for tab selection.
- [x] Add observable tab presentation properties and unit tests.
- [x] Wire the demo host to the reusable tab strip.
- [x] Add the initial RTL browser-tab layout, right-aligned titles, RTL insertion direction, and RTL mouse-wheel navigation.
- [x] Owner-validated RTL visual and tab interaction behavior in the Windows Demo; accessibility remains part of hardening.

## Phase 3 — Tab lifecycle and interaction
- [x] Pinned-first ordering and insertion constraints.
- [x] Core close protection using CanClose and unsaved-change state.
- [x] Async close guard with host confirmation and cancellation.
- [x] Ctrl+Tab / Ctrl+Shift+Tab, Ctrl+W, Ctrl+T, and Ctrl+1…Ctrl+9 within focused TabStrip.
- [x] Global host-Window keyboard shortcut routing with opt-out support.
- [x] Mouse-wheel tab navigation over TabStrip.
- [x] Reopen recently closed tabs with bounded Core history, Ctrl+Shift+T, and an Overflow menu action.

## Phase 4 — Drag and drop
- [x] Drag threshold and pointer feedback.
- [x] Reorder and insertion indicator.
- [x] Cancellation and invalid-drop recovery (no mutation until a valid drop).
- [x] Pointer-tracked `TabDragSession` for local reorder and live tear-off without the blocking OLE drag loop.
- [x] Move the floating host with the pointer while the left mouse button remains pressed.
- [x] Preview valid cross-window insertion targets and commit only on release.
- [x] Escape/lost-capture rollback, including drags originating from floating hosts.
- [x] Auto-scroll tab-strip overflow when dragging near its edges using a UI dispatcher timer.

## Phase 5 — Floating windows
- [x] Tear-off and floating host lifecycle (initial WPF host factory and registry).
- [x] Re-attach all tabs to primary window when a floating window closes.
- [x] Cross-window merge by dropping onto an existing tab header.
- [x] Live cross-window merge preview for tab headers and empty tab-strip space.
- [ ] Manual validation of chromeless caption hit testing, resize, and window commands.
- [x] Owner manually tested the latest live-drag experience in the Windows Demo and reported a good result.
- [ ] Multi-monitor and DPI validation, including live drag transitions.
- [x] Add an explicit per-tab re-attach command.
- [x] Keep empty floating hosts open after individual tab re-attach.
- [x] Add initial ChromelessWindow using WPF WindowChrome.
- [x] Integrate TabStrip into the caption row for primary and floating hosts.
- [x] Support dropping onto empty tab-strip space.
- [x] Replace OLE-based tear-off with live pointer-tracked drag sessions.
- [x] Move the floating host with the pointer while the drag remains active.
- [x] Show cross-window insertion preview and commit only on mouse release.
- [x] Roll back to the original host on Escape/cancel, including when the source is a floating host.

## Phase 6 — Persistence and hardening
- [ ] Versioned workspace layout serialization.
- [ ] Restore windows, tab order, and active tabs.
- [ ] Complete RTL validation, accessibility, memory, and performance testing.
- [ ] Documentation and release packaging.
