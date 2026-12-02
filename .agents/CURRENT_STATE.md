# Current Project State

Last reviewed against repository changes: 2026-12-03

## Overall status
Early development — Core and browser-style WPF UI are implemented. Initial floating-window lifecycle is now implemented in the WPF layer: tear-off creates a logical window and host, tabs can be dropped onto tabs in another window, and closing a floating window reattaches its tabs to the primary window. Core remains WPF-independent.

## Verified implementation
- [x] .NET solution and project boundaries.
- [x] Core logical tab model and per-window TabManager.
- [x] WorkspaceWindow and WorkspaceManager lifecycle coordination.
- [x] Cross-window logical tab transfer with tab instance/state preservation.
- [x] WPF FloatingWindowManager maps logical workspace windows to WPF host windows using an application-supplied factory.
- [x] Tear-off drag outside a host creates a floating window and transfers the logical tab.
- [x] Cross-window drag/drop onto another tab header merges tabs without moving WPF visuals.
- [x] Closing a floating window reattaches all tabs to the primary window; conflicting IDs cancel close.
- [x] Tab context menu offers Move to main window; empty floating hosts close and are removed.
- [x] Unit tests for core lifecycle and transfer behavior.
- [x] Light and Dark theme resource dictionaries and runtime switching.
- [x] Reusable WPF TabStrip and TabHeader controls.
- [x] Active and hover visual states, pinned and unsaved-change indicators.
- [x] Per-tab Activate, Pin/Unpin, and Close context menu.
- [x] Overflow menu for selecting tabs.
- [x] New Tab request event and demo host integration.
- [x] WorkspaceTab implements INotifyPropertyChanged for title, pin state, closeability, and unsaved-change state.
- [x] TabManager enforces pinned-first ordering for add, pin/unpin, move, and transfer.
- [x] Direct removal cannot bypass CanClose or unsaved-change protection.
- [x] Async TabManager.CloseAsync with host-supplied confirmation and cancellation support.
- [x] TabStrip routes close button, context-menu close, and Ctrl+W through CloseAsync.
- [x] Demo includes a sample dirty tab and Yes/No discard confirmation.
- [x] Ctrl+Tab / Ctrl+Shift+Tab, Ctrl+W, Ctrl+T, Ctrl+1…Ctrl+9 shortcuts routed from the host Window.
- [x] Numeric shortcuts support both top-row digits and numpad digits.
- [x] Host-window shortcut routing can be disabled through TabStrip.EnableWindowShortcuts.
- [x] Ctrl+Shift+T and overflow-menu action reopen the most recently closed tab.
- [x] Recently closed history defaults to 10 entries and can be disabled or resized through TabManager.RecentlyClosedLimit.
- [x] Drag-to-reorder starts after the system drag threshold and uses native WPF drag/drop.
- [x] Drop targets show a directional insertion indicator and validate pinned/unpinned boundaries.
- [x] Escape/cancel leaves tab order unchanged; invalid drop targets are rejected safely.
- [x] Reopening preserves the WorkspaceTab instance/state, restores its approximate index, and enforces pinned-first ordering.
- [x] Mouse-wheel tab navigation while pointer is over the TabStrip.
- [x] Unit tests for property notifications, pinned ordering, transfer safety, close protection, async close confirmation, and recently closed history.
- [x] STA WPF integration tests for TabHeader active-state tracking, drop-target setup, TabStrip collection/reopen synchronization, floating host creation, logical transfer, re-attach on close, and duplicate-ID close protection.

## UI API snapshot
- `WorkspaceTheme`: Light and Dark.
- `ThemeManager.ApplyTheme(ResourceDictionary, WorkspaceTheme)`.
- `TabStrip.Manager`: binds one logical TabManager.
- `TabStrip.EnableWindowShortcuts`: enables host-window-level browser shortcuts; defaults to true.
- `TabStrip.NewTabRequested` and `TabStrip.TabActivated`.
- `TabStrip.ConfirmUnsavedChangesAsync`: host callback used for dirty-tab close confirmation.
- `TabStrip.CloseFailed`: reports exceptions raised by the close guard.
- `TabHeader`: reusable tab visual with Tab and Manager dependency properties.
- Core remains WPF-independent; the UI layer owns all visual controls.

## Validation
- Browser-style UI foundation CI run #38 succeeded: https://github.com/Geeky-Pro/Tarboosh.TabbedWorkspace/actions/runs/46982637927
- Pinned ordering, transfer safety, keyboard/mouse navigation, reusable header, and tests passed Windows CI run #67: https://github.com/Geeky-Pro/Tarboosh.TabbedWorkspace/actions/runs/46984326804
- Async close-guard and direct-removal regression tests passed Windows CI run #82: https://github.com/Geeky-Pro/Tarboosh.TabbedWorkspace/actions/runs/46985203594
- Host-window shortcut routing and the aligned xUnit v2 integration-test project passed Windows CI run #90: https://github.com/Geeky-Pro/Tarboosh.TabbedWorkspace/actions/runs/46988141334
- Recently closed tab history and UI reopening passed Windows CI run #95 (Restore, Build, and Test; 40 Core tests): https://github.com/Geeky-Pro/Tarboosh.TabbedWorkspace/actions/runs/46988571777
- Drag/drop UI implementation passed Windows CI run #106 (Restore, Build, Test; 40 Core tests): https://github.com/Geeky-Pro/Tarboosh.TabbedWorkspace/actions/runs/46989222062
- Windows CI run #114 passed 40 Core unit tests and 3 STA WPF integration tests: https://github.com/Geeky-Pro/Tarboosh.TabbedWorkspace/actions/runs/46989877990
- User manually validated the pre-floating tab interactions (reorder, shortcuts, and related UI) in the Windows demo.
- Floating-window lifecycle passed CI run #130 (40 Core tests and 6 WPF integration tests): https://github.com/Geeky-Pro/Tarboosh.TabbedWorkspace/actions/runs/46993335898
- Windows CI run #132 passed 40 Core tests and 6 WPF integration tests without analyzer warnings: https://github.com/Geeky-Pro/Tarboosh.TabbedWorkspace/actions/runs/46993690810
- Windows CI run #146 passed 40 Core tests and 7 WPF integration tests, including explicit per-tab re-attach and empty floating-host cleanup: https://github.com/Geeky-Pro/Tarboosh.TabbedWorkspace/actions/runs/46994256214
- Manual floating-window tear-off, cross-window drop, multi-monitor placement, and close/re-attach validation remain outstanding.

## Known limitations / not implemented
- Initial floating WPF host lifecycle, tear-off, cross-window tab drop, close-to-primary re-attach, and explicit per-tab re-attach are implemented; manual runtime validation remains pending.
- Workspace layout serialization/restoration is not implemented.
- RTL, accessibility, DPI, and multi-monitor validation remain pending.
- Workspace-wide tab ID uniqueness is not enforced.

## Next actions
1. Manually validate tear-off by dragging a tab outside its host window, then drop it onto a tab in another window to merge.
2. Test the tab context-menu action Move to main window and closing a floating host with multiple tabs.
3. Validate floating-window placement, ownership, DPI, and multi-monitor behavior.
4. Add drop targets for empty tab-strip space and broaden WPF interaction tests.
5. Proceed to versioned workspace layout persistence.
