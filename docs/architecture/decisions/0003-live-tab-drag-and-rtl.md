# ADR 0003: Live Tab Drag and RTL Interaction

- Status: Accepted
- Date: 2026-12-03

## Context

The current tear-off implementation starts a native WPF OLE drag operation with `DragDrop.DoDragDrop`. That API owns the interaction loop until the pointer is released, so the application cannot create and move a floating host continuously during the gesture or render a live merge preview in another host.

The workspace is also intended for RTL applications. Mirroring only the text is insufficient: tab sequence, insertion-side hit testing, New Tab placement, wheel navigation, and window-command placement must agree with the visual direction.

## Decisions

### Live drag interaction

- The drag gesture is initiated with the left mouse button after the existing Windows system drag threshold is crossed. The right mouse button remains reserved for context menus.
- A WPF-owned `TabDragSession` will track pointer movement and release/cancellation. The live tear-off path must not depend on the blocking `DragDrop.DoDragDrop` loop.
- Reordering within a strip, tearing off into a floating host, and merging into another host are phases of one drag session.
- Leaving the source tab-strip region creates a floating host while the left button remains pressed. The host follows the desktop pointer until release or cancellation.
- A target host shows a transient insertion preview while the pointer is over its tab strip. Existing tab headers show the insertion marker; empty strip space shows a strip-level preview. The detached host becomes translucent while a valid target preview is visible beneath it. The logical transfer is committed only on mouse release over a valid target.
- While the pointer remains near a horizontal viewport edge and more tab content is available, a UI dispatcher timer scrolls the strip and recalculates the insertion preview.
- Escape, lost capture, source/target closure, invalid targets, and exceptions must clean up transient preview/capture state and leave the tab owned by a valid workspace window.
- A drag originating in a floating host must be cancellable back to that original host. The implementation must therefore prevent automatic empty-host cleanup from destroying the source host before the session commits or rolls back.
- A floating host that remains empty after a successful transfer is closed using the existing empty-host lifecycle.
- The drag payload remains logical identity only. Never move or reparent a WPF view, Window, or FrameworkElement between hosts.
- Existing pinned-first constraints remain authoritative for every preview and commit. Preview must never advertise an insertion that the Core manager would reject.

### RTL layout and interaction

- `FlowDirection` is inherited from the host window; the reusable library does not force every consumer into RTL.
- In RTL, the first logical tab is laid out at the right, and subsequent tabs progress toward the left.
- The New Tab button is part of the horizontal tab sequence and appears immediately to the left of the RTL tab group.
- Window command controls occupy the physical left edge of the caption row. The control group itself keeps a stable left-to-right button order.
- Tab titles are right-aligned. With the RTL tab-header flow, the close button is positioned to the left of the title.
- Insertion-side calculations and visual insertion markers map pointer coordinates to logical tab indices according to the active FlowDirection.
- Mouse-wheel tab navigation follows the visual direction. Keyboard shortcuts continue to follow the logical tab sequence.
- Overflow scrolling and pinned/unpinned boundaries must be tested in both LTR and RTL.

## Consequences

- The UI layer owns drag session state, capture, pointer geometry, target discovery, and transient previews. Core remains unaware of WPF.
- The `TabDragSession` implementation includes overflow-edge auto-scroll; full Windows interaction and mixed-DPI manual validation remain follow-up work.
- `WorkspaceManager.TransferTab` remains the only cross-window logical transfer mechanism.
- A drag session may temporarily hold an otherwise-empty floating source host open so Escape can restore the original location.
- The initial RTL layout and insertion-direction changes can be delivered independently of the live drag engine, but the full drag preview/commit path must use the same direction-aware index calculation.
- The Demo uses RTL as the reference presentation while reusable controls continue to inherit a consumer's chosen direction.

## Alternatives considered

1. **Continue using `DragDrop.DoDragDrop` for live tear-off:** rejected because its blocking drag loop prevents the required live host lifecycle and preview coordination.
2. **Move the existing WPF tab content visual between windows:** rejected because visual ownership cannot safely cross WPF window trees; destination hosts must resolve their own views.
3. **Force RTL inside the reusable TabStrip:** rejected because the library must also support LTR consumers and should inherit host direction.
4. **Keep New Tab as a detached DockPanel button:** rejected because it cannot remain adjacent to the end of the tab sequence in both layout directions.
