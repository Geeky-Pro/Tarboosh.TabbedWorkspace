# Current Project State

Last reviewed against repository changes: 2026-12-03

## Overall status
Early development — Core coordination and the first browser-style WPF UI are implemented. The reusable tab header, pinned ordering, overflow access, and basic navigation interactions now pass Windows CI.

## Verified implementation
- [x] .NET solution and project boundaries.
- [x] Core logical tab model and per-window TabManager.
- [x] WorkspaceWindow and WorkspaceManager lifecycle coordination.
- [x] Cross-window logical tab transfer with tab instance/state preservation.
- [x] Unit tests for core lifecycle and transfer behavior.
- [x] Light and Dark theme resource dictionaries and runtime switching.
- [x] Reusable TabStrip and TabHeader controls.
- [x] Active and hover visual states, pinned and unsaved-change indicators.
- [x] Per-tab Activate, Pin/Unpin, and Close context menu.
- [x] Overflow menu for selecting tabs.
- [x] New Tab request event and demo host integration.
- [x] WorkspaceTab implements INotifyPropertyChanged for title, pin state, closeability, and unsaved-change state.
- [x] TabManager enforces pinned-first ordering for add, pin/unpin, move, and transfer.
- [x] Tabs with CanClose=false are protected at the Core Remove boundary.
- [x] Ctrl+Tab / Ctrl+Shift+Tab, Ctrl+W, Ctrl+T, Ctrl+1…Ctrl+9 shortcuts when focus is within the TabStrip.
- [x] Mouse-wheel tab navigation while pointer is over the TabStrip.
- [x] Unit tests for tab property notifications, pinned ordering, close protection, and safe transfer prevalidation.

## UI API snapshot
- `WorkspaceTheme`: Light and Dark.
- `ThemeManager.ApplyTheme(ResourceDictionary, WorkspaceTheme)`.
- `TabStrip.Manager`: binds one logical TabManager.
- `TabStrip.NewTabRequested` and `TabStrip.TabActivated`.
- `TabHeader`: reusable tab visual with Tab and Manager dependency properties.
- Core remains WPF-independent; the UI layer owns all visual controls.

## Validation
- Browser-style UI foundation CI run #38 succeeded: https://github.com/Geeky-Pro/Tarboosh.TabbedWorkspace/actions/runs/46982637927
- Latest pinned ordering, transfer safety, keyboard/mouse navigation, reusable header, and test changes passed Windows CI run #67: https://github.com/Geeky-Pro/Tarboosh.TabbedWorkspace/actions/runs/46984326804
- No local Windows runtime visual validation has been performed.

## Known limitations / not implemented
- Close protection currently uses CanClose; asynchronous unsaved-change confirmation is not implemented.
- Keyboard shortcuts are handled when keyboard focus is within the TabStrip, not yet globally at the host-window level.
- Mouse-wheel navigation is limited to pointer interaction over the TabStrip.
- Drag reorder and tear-off are not implemented.
- Floating WPF windows, re-attach, and merge UI remain deferred.
- Workspace layout serialization/restoration is not implemented.
- RTL, accessibility, DPI, and multi-monitor validation remain pending.
- Workspace-wide tab ID uniqueness is not enforced.

## Next actions
1. Implement a host-level close-request/guard contract for unsaved changes.
2. Add global keyboard shortcut routing and reopen-closed-tab support.
3. Validate RTL and accessibility behavior on Windows.
4. Add drag reorder only after interaction behavior is stable.
5. Keep floating-window implementation deferred until tab interactions are stable.
