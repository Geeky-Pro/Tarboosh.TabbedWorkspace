# Architecture Overview

## Goals
Tarboosh.TabbedWorkspace is a reusable WPF workspace engine with a browser-like tab interaction model. It is intentionally smaller in scope than a general-purpose IDE docking framework.

## Project boundaries
- Tarboosh.TabbedWorkspace: framework-independent models and workspace/tab lifecycle logic.
- Tarboosh.UI: WPF controls, templates, styles, theme dictionaries, and presentation behaviors.
- Demo: executable reference host for manual validation.
- Tests: automated verification of core behavior and future WPF integration.

## Runtime model
A logical workspace is coordinated by `WorkspaceManager` and contains zero or more `WorkspaceWindow` instances. Each logical window owns one `TabManager`, an ordered collection of tab descriptors, and one active tab. A workspace may be empty; applications decide when to create a logical window.

`WorkspaceWindow` is a domain object, not a WPF `Window`. Core must not retain WPF Window, FrameworkElement, DispatcherObject, or other visual instances. The UI layer resolves a tab's content key and state into a view.

## Core coordination
- `WorkspaceManager` creates, activates, and removes logical windows.
- A window can be removed only when it has no tabs.
- Removing the final empty window is allowed; the active window becomes null.
- `TransferTab` moves the same logical `WorkspaceTab` instance between two distinct registered windows.
- Transfer validates source, destination, tab, duplicate destination IDs, and insertion index before mutating the source.
- Both tab collections are updated before transfer notifications are published. Observer exceptions propagate, but the completed transfer is not rolled back.
- Tab IDs are currently unique within each `TabManager`; workspace-wide uniqueness is not enforced.
- Same-window transfer is not supported; use `TabManager.Move` to reorder tabs.

When a tab moves between windows, the destination WPF host must create/resolve its own view. Never move or reparent the same live WPF visual between windows.

## Presentation components
- `ChromelessWindow`: reusable WPF Window base configured with `WindowChrome` to provide a custom caption area while preserving resizing.
- `WindowChromeControls`: reusable minimize, maximize/restore, and close commands for the caption area.
- `TabStrip` and `TabHeader`: browser-style horizontal tab presentation integrated into the caption row.
- `FloatingWindowManager`: maps logical workspace windows to WPF hosts and coordinates tear-off, re-attach, and cross-window transfers.
- The application host composes the caption row, tab strip, window controls, and active content view.
- `WorkspaceSerializer` and `WorkspaceRestorer` capture and restore versioned workspace layout metadata only; business state and live views remain consumer-owned.

## Design constraints
- Horizontal tabs only; vertical tabs are out of scope.
- Floating-window workflows are in scope, but follow core lifecycle stability.
- No docking panels, split-pane layout engine, or IDE-style docking framework.
- Light and Dark themes are first-class.
- RTL layout and interaction must be tested explicitly.
- Closing a tab may require an asynchronous guard when unsaved changes exist.
- Workspace persistence must not serialize business data or live view instances.
