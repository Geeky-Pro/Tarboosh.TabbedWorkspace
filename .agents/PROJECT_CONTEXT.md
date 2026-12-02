# Project Context — Tarboosh.TabbedWorkspace

Last reviewed: 2026-12-03

## 1. Product identity
- **Name:** Tarboosh.TabbedWorkspace
- **Repository:** https://github.com/Geeky-Pro/Tarboosh.TabbedWorkspace
- **Owner namespace:** Geeky-Pro
- **Product type:** Reusable custom tabbed workspace engine for desktop WPF applications.
- **Primary technology:** C#, .NET 10, WPF.
- **Maturity:** Early development; initial browser UI and floating-window lifecycle are implemented. APIs are not stable yet.

## 2. Vision and goal
Build a polished, reusable browser-style tabbed workspace for Tarboosh desktop applications. The interaction model should feel familiar to users of modern desktop browsers while using an original Tarboosh visual language. The library should be independent of any single business application and reusable by other WPF hosts.

The goal is a focused tabbed workspace—not a general-purpose IDE docking framework.

## 3. Product scope

### Included
- Horizontal browser-style tabs.
- Active, inactive, hover, pinned, and modified/unsaved states.
- Add, activate, close, reopen, pin, unpin, and reorder tabs.
- Overflow handling, context menus, keyboard shortcuts, and mouse-wheel navigation.
- Custom Tarboosh design system with Light and Dark themes.
- Drag-and-drop reordering with insertion feedback.
- Floating windows: tear-off, re-attach, and merge tabs between windows.
- Close guards, including asynchronous confirmation for unsaved changes.
- Versioned workspace layout persistence.
- RTL-aware layout and interactions.
- Accessibility, DPI scaling, multi-monitor support, and performance hardening.

### Explicitly excluded
- Vertical tab strips.
- General-purpose docking panels.
- Split-pane or tiling workspace layouts.
- Persistence of business records or document contents.
- Using a commercial tab/docking control suite as the engine foundation.
- Reproducing another product's exact visual design or proprietary assets.

## 4. Technology and solution boundaries
- `src/Tarboosh.TabbedWorkspace`: framework-independent logical state and behavior. Target: `net10.0`.
- `src/Tarboosh.UI`: WPF controls, templates, styles, themes, and presentation behaviors. Target: `net10.0-windows`.
- `src/Tarboosh.TabbedWorkspace.Demo`: standalone WPF reference host.
- `tests/Tarboosh.TabbedWorkspace.Tests`: Core unit tests.
- `tests/Tarboosh.TabbedWorkspace.IntegrationTests`: future WPF integration tests.
- `docs/`: architecture, specifications, ADRs, and roadmap.

## 5. Architectural principles
1. **State/UI separation:** Core owns logical state; WPF UI resolves logical content into views.
2. **No visual ownership leakage:** Core must not retain `Window`, `FrameworkElement`, or other WPF visual instances.
3. **Logical transfer:** moving a tab transfers its stable identity and state. The destination host creates a new view. Never move the same WPF visual between parents/windows.
4. **Shared coordination:** a future `WorkspaceManager` coordinates logical workspace windows and tab transfers.
5. **Window-local tabs:** each logical `WorkspaceWindow` owns a `TabManager`, ordered tabs, and active tab identity.
6. **Safe close:** close requests must respect `CanClose` and unsaved-change guards; asynchronous guards may be required.
7. **Layout-only persistence:** serialize window/tab layout metadata and stable content identifiers, never business document payloads or live view instances.
8. **Phased complexity:** stabilize tab lifecycle before implementing floating WPF windows.

## 6. Planned conceptual components
These are design targets, not necessarily implemented:
- `WorkspaceManager`: owns logical workspace windows and coordinates cross-window operations.
- `WorkspaceWindow`: logical window identity and its tab collection/manager.
- `TabManager`: per-window membership, ordering, activation, and lifecycle events.
- `WorkspaceEvents`: clear event contracts for workspace-level changes, if needed by the design.
- `WindowRegistry`: maps logical window identities to WPF presentation hosts.
- `WorkspaceHost`: WPF composition root for tab strip and active content.
- `TabStrip`, `TabHeader`, `NewTabButton`: browser-style controls.
- `FloatingWindowManager`: WPF-only registry/orchestrator mapping logical workspace windows to WPF host windows.
- `WorkspaceSerializer` / `WorkspaceRestorer`: versioned layout persistence.

Do not create all planned types speculatively. Implement the smallest coherent API required by the current milestone and tests.

## 7. Accepted decisions
- Custom WPF engine using C# and .NET 10.
- Horizontal tabs only.
- Browser-style interaction, original Tarboosh styling.
- Light and Dark themes.
- Floating workflows are required but deferred until core lifecycle and drag/reorder are stable.
- No docking panels or split layouts.
- Core is framework-independent and never owns WPF visual instances.
- Workspace layout persistence excludes business data.
- RTL, accessibility, DPI, and multi-monitor are explicit hardening requirements.
- No license choice has been made. Do not add a LICENSE file without explicit owner approval.

See `docs/architecture/decisions/0001-project-scope-and-architecture.md` and `docs/architecture/decisions/0002-floating-window-host-lifecycle.md`.

## 8. Roadmap
1. Foundation and architecture.
2. Browser-style WPF UI.
3. Tab lifecycle and interactions (close guards, pin constraints, reopen, shortcuts, wheel).
4. Drag and drop.
5. Floating windows and cross-window transfer.
6. Versioned persistence and hardening.

See `docs/development/roadmap.md` for the maintained checklist.

## 9. Engineering expectations
- Use clear, idiomatic C# and nullable-aware APIs.
- Keep the Core free from WPF references.
- Keep UI-specific dependencies in `Tarboosh.UI`.
- Test identity, ordering, activation, removal, invalid inputs, and event semantics.
- Design cross-window transfers to be atomic or safely recoverable; do not lose tabs on partial failure.
- Prefer explicit identifiers and stable content keys over storing UI instances.
- Do not add packages without explaining why.
- Keep docs and tests aligned with code.
- Report unverified build/CI status honestly.

## 10. Current starting point
The repository now contains the Core workspace coordinator, browser-style WPF tab controls, lifecycle protections, drag reorder, and the initial floating-window host lifecycle. Consult `.agents/CURRENT_STATE.md` for verified implementation details, CI evidence, and remaining validation work.
