# Current Project State

Last reviewed against repository changes: 2026-12-03

## Overall status
Early development — Core coordination and the first browser-style WPF UI are implemented. Reusable tab headers, pinned ordering, overflow, host-window keyboard shortcuts, and asynchronous dirty-tab close confirmation are implemented. The latest completed baseline CI run (#82) succeeded; host-window shortcut changes are awaiting CI validation.

## Verified implementation
- [x] .NET solution and project boundaries.
- [x] Core logical tab model and per-window TabManager.
- [x] WorkspaceWindow and WorkspaceManager lifecycle coordination.
- [x] Cross-window logical tab transfer with tab instance/state preservation.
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
- [x] Mouse-wheel tab navigation while pointer is over the TabStrip.
- [x] Unit tests for property notifications, pinned ordering, transfer safety, close protection, and async close confirmation.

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
- Host-window shortcut routing is committed; its Windows CI run is pending.
- No local Windows runtime visual validation has been performed.

## Known limitations / not implemented
- Recently closed tabs and reopen support are not implemented.
- Drag reorder and tear-off are not implemented.
- Floating WPF windows, re-attach, and merge UI remain deferred.
- Workspace layout serialization/restoration is not implemented.
- RTL, accessibility, DPI, and multi-monitor validation remain pending.
- Workspace-wide tab ID uniqueness is not enforced.

## Next actions
1. Verify Windows CI for host-window keyboard shortcut routing.
2. Add recently closed tab history and reopen behavior with explicit state/identity rules.
3. Validate RTL and accessibility behavior on Windows.
4. Add drag reorder only after interaction behavior is stable.
5. Keep floating-window implementation deferred until tab interactions are stable.
