# Current Project State

Last reviewed against repository changes: 2026-12-03

## Overall status
Early development — Core coordination and the first browser-style WPF UI are implemented. Reusable tab headers, pinned ordering, overflow, navigation shortcuts, and asynchronous dirty-tab close confirmation are implemented and passing Windows CI.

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
- [x] Ctrl+Tab / Ctrl+Shift+Tab, Ctrl+W, Ctrl+T, Ctrl+1…Ctrl+9 shortcuts when focus is within the TabStrip.
- [x] Mouse-wheel tab navigation while pointer is over the TabStrip.
- [x] Unit tests for property notifications, pinned ordering, transfer safety, close protection, and async close confirmation.

## UI API snapshot
- `WorkspaceTheme`: Light and Dark.
- `ThemeManager.ApplyTheme(ResourceDictionary, WorkspaceTheme)`.
- `TabStrip.Manager`: binds one logical TabManager.
- `TabStrip.NewTabRequested` and `TabStrip.TabActivated`.
- `TabStrip.ConfirmUnsavedChangesAsync`: host callback used for dirty-tab close confirmation.
- `TabStrip.CloseFailed`: reports exceptions raised by the close guard.
- `TabHeader`: reusable tab visual with Tab and Manager dependency properties.
- Core remains WPF-independent; the UI layer owns all visual controls.

## Validation
- Browser-style UI foundation CI run #38 succeeded: https://github.com/Geeky-Pro/Tarboosh.TabbedWorkspace/actions/runs/46982637927
- Pinned ordering, transfer safety, keyboard/mouse navigation, reusable header, and tests passed Windows CI run #67: https://github.com/Geeky-Pro/Tarboosh.TabbedWorkspace/actions/runs/46984326804
- The async close-guard implementation and its tests have passed Build and Test steps in CI; the latest test commit is being checked.
- No local Windows runtime visual validation has been performed.

## Known limitations / not implemented
- Keyboard shortcuts are handled when keyboard focus is within the TabStrip, not yet globally at the host-window level.
- Mouse-wheel navigation is limited to pointer interaction over the TabStrip.
- Drag reorder and tear-off are not implemented.
- Floating WPF windows, re-attach, and merge UI remain deferred.
- Workspace layout serialization/restoration is not implemented.
- RTL, accessibility, DPI, and multi-monitor validation remain pending.
- Workspace-wide tab ID uniqueness is not enforced.

## Next actions
1. Verify CI for the final dirty-tab removal guard and README updates.
2. Add global keyboard shortcut routing and reopen-closed-tab support.
3. Validate RTL and accessibility behavior on Windows.
4. Add drag reorder only after interaction behavior is stable.
5. Keep floating-window implementation deferred until tab interactions are stable.
