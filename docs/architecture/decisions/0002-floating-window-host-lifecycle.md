# ADR 0002: Floating Window Host Lifecycle

- Status: Accepted
- Date: 2026-12-03

## Context

The product requires browser-like tab tear-off, multiple independent WPF windows, cross-window tab movement, and safe re-attachment. The existing Core already models logical workspace windows and transfers tabs without depending on WPF. The presentation layer now needs to map those logical windows to real WPF hosts without leaking visual ownership into Core.

## Decision

### Ownership boundaries

- `WorkspaceManager` remains the sole owner of logical `WorkspaceWindow` instances and cross-window tab transfers.
- `FloatingWindowManager` lives in `Tarboosh.UI`; it maps logical workspace-window IDs to WPF `Window` instances.
- The host application supplies a `Func<WorkspaceWindow, Window>` factory. Each destination host creates its own TabStrip and resolves the active tab's `ContentKey` into a new view.
- Core never stores a WPF `Window`, `FrameworkElement`, or active view.

### Tear-off and merge

- A drag payload contains only the shared `WorkspaceManager` reference, source logical-window ID, and tab ID.
- If a drag ends outside its source host window, `FloatingWindowManager.TearOffTab` creates a logical window and host at the actual cursor drop location, then transfers the tab using `WorkspaceManager.TransferTab`. The position is expressed in WPF device-independent screen coordinates; the WPF UI converts the native cursor's physical pixels before passing it to the manager.
- Dropping on a tab header in another window transfers the same logical tab instance/state to the target window. Pinned-first insertion validation remains enforced by Core.
- The destination host creates its own view after the logical transfer; live WPF elements are never moved between windows.
- A floating WPF host is owned by its source host when the source is visible.

### Closing and re-attachment

- Closing a floating window reattaches all its tabs to the registered primary logical window.
- The close is cancelled if the primary destination is unavailable or a duplicate tab ID prevents a safe transfer.
- A floating host remains open while it owns at least one tab. Closing its final tab or transferring that tab to another window automatically closes the WPF host and removes its empty logical window.
- When the user closes a non-empty floating host, all tabs are safely reattached to the primary window before the host closes.
- Application shutdown explicitly detaches floating-window handlers and closes registered floating hosts after attempting re-attachment.

## Consequences

- The Core project remains framework-independent.
- The demo uses one shared `WorkspaceManager` and a host factory for floating windows.
- Applications using `FloatingWindowManager` must register one primary WPF host and provide a factory that builds a host for each logical `WorkspaceWindow`.
- Current cross-window merge targets an existing tab header. Dropping onto empty tab-strip space remains follow-up work. A per-tab **Move to main window** context action is implemented.
- Workspace-wide tab-ID uniqueness is not yet enforced; close-to-primary re-attachment safely refuses conflicting IDs.
- Cursor-relative placement is implemented with physical-pixel-to-DIP conversion. Actual placement across monitors with different DPI scales, RTL, and accessibility still require validation.

## Alternatives considered

1. **Put WPF Window references in Core:** rejected because it breaks framework independence and testability.
2. **Move the existing tab content visual between windows:** rejected because a WPF visual cannot have multiple parents and its lifetime belongs to its host.
3. **Let each floating window own an independent WorkspaceManager:** rejected because cross-window transfer and shared lifecycle would become fragmented.
4. **Create a generic docking framework:** rejected as out of scope; the product needs browser-style floating windows, not arbitrary docking layouts.
