# Current Project State

Last reviewed against repository changes: 2026-12-04

## Overall status
Early development — Core, browser-style WPF UI, initial floating-window lifecycle, and the first chromeless window host are implemented. The Demo now places tabs in the custom window caption row using WPF WindowChrome. Core remains WPF-independent.

## Verified implementation
- [x] .NET solution and project boundaries.
- [x] Core logical tab model and per-window TabManager.
- [x] WorkspaceWindow and WorkspaceManager lifecycle coordination.
- [x] Cross-window logical tab transfer with tab instance/state preservation.
- [x] WPF FloatingWindowManager maps logical workspace windows to WPF host windows using an application-supplied factory.
- [x] Tear-off drag outside a host creates a floating window and transfers the logical tab.
- [x] Cross-window drag/drop onto another tab header or empty tab-strip viewport merges tabs without moving WPF visuals.
- [x] Closing a floating window reattaches all tabs to the primary window; conflicting IDs cancel close.
- [x] Tab context menu offers Move to main window; floating hosts automatically close when their final tab is closed or transferred out.
- [x] Reusable ChromelessWindow based on WPF WindowChrome, retaining resize behavior.
- [x] Reusable WindowChromeControls for minimize, maximize/restore, and close.
- [x] Main Demo and floating hosts place the TabStrip in the custom caption row.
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
- [x] STA WPF integration tests for TabHeader active-state tracking, drop-target setup, TabStrip collection/reopen synchronization, floating host creation, logical transfer, re-attach on close, duplicate-ID close protection, and ChromelessWindow configuration.
- [x] TabHeader releases mouse capture before starting a drag to make the gesture consistent when the child tab button owns capture.
- [x] Initial RTL browser-tab layout: window commands on the physical left, tab group flows from right to left, New Tab is appended at the visual left edge of the tab group, and title/close placement follows RTL.
- [x] RTL-aware before/after insertion-side calculation and mouse-wheel navigation direction.
- [x] Caption dragging ignores descendants of buttons, including the New Tab button.
- [x] Custom WPF `TabDragSession` replaces the blocking OLE drag loop for workspace-managed strips and tracks the left-button gesture through capture, move, release, and cancellation.
- [x] Leaving the source tab-strip region creates a floating host during the active gesture; the host follows the cursor while preserving the pointer's position within the dragged header.
- [x] Live drag previews valid tab-header insertion positions and empty-strip targets in other workspace windows; the floating drag host becomes translucent while the destination preview is shown.
- [x] Releasing over a valid target commits through `WorkspaceManager.TransferTab` or `TabManager.Move`; releasing outside a target leaves the tab in its floating host.
- [x] Escape, lost mouse capture, and host unload trigger rollback; floating source hosts use a drag-hold lease so a temporarily empty source can be restored.
- [x] Live drag hosts are not owned by the temporary source host, preventing owner shutdown from closing the in-progress dragged tab window.
- [x] Added integration tests for floating source drag holds and independent drag-host lifetime.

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
- Owner manually validated cursor-relative tear-off placement on Windows after the `GetCursorPos` accessibility correction; the floating window now opens at the drop location.
- GitHub Actions run #172 completed Restore and Build successfully, and passed all 40 Core tests plus 10 of 11 WPF integration tests. The remaining position test failed only because it compared fractional coordinates exactly (`640.5` expected vs `641` actual); the assertion now allows WPF's half-DIP rounding.
- Manual validation of active/inactive tear-off and cursor-relative placement is confirmed by the owner. Caption hit testing, resize/window commands, multi-monitor DPI, cross-window merge, and close/re-attach still need broader manual validation.
- Windows CI run #153 passed Restore, Build, and Test for the chromeless-window branch: https://github.com/Geeky-Pro/Tarboosh.TabbedWorkspace/actions/runs/47002527511.
- Windows CI run #177 passed Restore, Build, and Test after the initial RTL implementation: 40 Core unit tests and 13 WPF integration tests passed with 0 build warnings and 0 build errors: https://github.com/Geeky-Pro/Tarboosh.TabbedWorkspace/actions/runs/47015631013.
- Windows CI run #187 passed Restore, Build, and Test for the pointer-tracked drag engine: 40 Core unit tests and 15 WPF integration tests passed with 0 build warnings and 0 build errors: https://github.com/Geeky-Pro/Tarboosh.TabbedWorkspace/actions/runs/47017249003.
- Windows CI run #190 passed Restore, Build, and Test after adding overflow-edge auto-scroll: 40 Core unit tests and 15 WPF integration tests passed with 0 build warnings and 0 build errors: https://github.com/Geeky-Pro/Tarboosh.TabbedWorkspace/actions/runs/47017685401.
- Windows CI run #191 passed after the final live-drag documentation update: 40 Core unit tests and 15 WPF integration tests passed with 0 build warnings and 0 build errors: https://github.com/Geeky-Pro/Tarboosh.TabbedWorkspace/actions/runs/47017877944.
- On 2026-12-04, the project owner manually validated the latest live tab-drag experience in the Windows Demo and reported that the result was good. This confirms the interactive drag milestone at the level tested by the owner; mixed-DPI and multi-monitor transitions remain a separate validation item.

## Known limitations / not implemented
- Initial floating WPF host lifecycle, tear-off, cross-window tab drop, close-to-primary re-attach, and explicit per-tab re-attach are implemented. Floating hosts close automatically when their final tab is closed or transferred out; the owner has manually confirmed cursor-relative tear-off placement.
- ChromelessWindow is an initial implementation; custom caption hit testing, maximize/restore behavior, resize borders, and Windows 10/11 behavior require manual validation.
- Workspace layout serialization/restoration is not implemented.
- Owner-confirmed RTL and live-drag validation is recorded; accessibility, mixed-DPI, and multi-monitor validation remain pending.
- Workspace-wide tab ID uniqueness is not enforced.

## Next actions
1. Complete manual validation of chromeless caption hit testing, resize borders, window controls, maximize/restore, and floating host close/re-attach behavior.
2. Validate floating-window ownership and pointer placement across monitors with different DPI scales.
3. Complete accessibility, performance, and memory hardening.
4. Design and implement versioned workspace layout persistence.
