# Tarboosh.TabbedWorkspace

A custom, modern browser-style tabbed workspace engine for WPF applications.

**Status: Early development — Core, browser-style UI, floating-window lifecycle, and the first embeddable `TabbedWorkspace` control prototype are implemented.** The first consumer-owned `ItemsSource` adapter prototype is implemented and covered by Windows CI; header customization and the wider MVVM API remain in progress.

## Product direction
- Horizontal browser-style tabs; vertical tabs are out of scope.
- Custom Tarboosh design system with Light and Dark themes.
- Tab activation, closing, pinning, pinned-first ordering, overflow, and context menus.
- Keyboard shortcuts and mouse-wheel tab navigation.
- Host-provided asynchronous confirmation before closing tabs with unsaved changes.
- Recently closed tab history (10 entries by default) and reopen support.
- Drag-to-reorder with insertion feedback and pinned/unpinned boundary enforcement.
- Tear-off by dragging a tab outside its host window; the floating window opens at the actual drop location rather than a fixed screen position.
- Drop a tab onto another window's tab header to merge while preserving logical tab state.
- Closing a floating window reattaches its tabs to the primary workspace.
- A floating tab's context menu provides **Move to main window**; floating hosts close automatically when their last tab is closed or moved elsewhere.
- Floating windows: tear-off, re-attach, and cross-window tab merging.
- RTL-aware presentation and interaction.
- Workspace layout persistence, excluding business-document data.

IDE-style docking panels and split-pane layouts are intentionally out of scope.

## Implemented so far
- Framework-independent `WorkspaceTab`, `TabManager`, `WorkspaceWindow`, and `WorkspaceManager`.
- Cross-window logical tab transfer that preserves tab instance and state.
- Reusable WPF `TabStrip`, `TabHeader`, and the initial embeddable `TabbedWorkspace` composition control.
- `TabbedWorkspace` dependency properties for `Manager`, consumer-owned `ItemsSource`/`ItemAdapter`, two-way `SelectedItem`/`SelectedIndex`, read-only `SelectedContent`, active/loading/error templates, tab header templates/selectors, item-container styles, and host close confirmation.
- WPF-side `IWorkspaceContentResolver` for asynchronous content creation with cancellation, loading/error feedback, stale-result protection, explicit consumer/host ownership, and opt-in per-host caching. Host-owned disposable content is released by its owning control; cross-window transfer always resolves a new destination-host view.
- Bidirectional `ObservableCollection<T>` synchronization for Add/Remove/Move/Replace/Reset, with pinned-order validation and dirty/non-closable removal protection.
- `IWorkspaceTabItemAdapter` and `DelegateWorkspaceTabItemAdapter<T>` for adapting application view models without inheritance requirements.
- Item `INotifyPropertyChanged` notifications can update logical tab metadata through the adapter; successful manager/UI closes and reorder operations are reflected back into the consumer collection.
- STA integration tests for selection synchronization and consumer collection synchronization, guarded close, adapter mapping, metadata updates, and event unsubscription.
- Light and Dark themes with runtime switching.
- Active/hover states, pinned and unsaved-change indicators.
- Per-tab Activate, Pin/Unpin, and Close context menu.
- Overflow menu for selecting tabs.
- Pinned-first ordering enforced by Core.
- Ctrl+Tab, Ctrl+Shift+Tab, Ctrl+W, Ctrl+T, Ctrl+Shift+T, and Ctrl+1…Ctrl+9 routed at the host Window level (enabled by default through `TabStrip.EnableWindowShortcuts`; works while focus is anywhere inside the host window).
- Reopen the most recently closed tab from the TabStrip overflow menu.
- Drag a tab past the system drag threshold and drop it before/after another tab to reorder; invalid pinned-boundary drops are rejected.
- Mouse-wheel tab navigation over the TabStrip.
- Async Core close guard and a host-supplied unsaved-change confirmation callback.
- Bounded recently closed history with `TabManager.ReopenLastClosed()`; configure `RecentlyClosedLimit` or set it to `0` to disable history.
- Demo app wired to the reusable controls and sample unsaved tab.
- WPF-only `FloatingWindowManager` with host registration, factory-based window creation, cross-window transfer, and close-to-primary re-attach.
- `ChromelessWindow` using WPF `WindowChrome`, with browser tabs integrated into the main and floating window caption rows.
- Reusable `WindowChromeControls` for minimize, maximize/restore, and close commands.

## Solution structure
- src/Tarboosh.TabbedWorkspace — framework-independent workspace state and behavior.
- src/Tarboosh.UI — WPF controls, styles, and themes.
- src/Tarboosh.TabbedWorkspace.Demo — interactive engine/floating-window demonstration app.
- samples/TabbedWorkspace.ConsumerSample — standalone consumer-style MVVM WPF application using the public embeddable control.
- tests/Tarboosh.TabbedWorkspace.Tests — core unit tests.
- tests/Tarboosh.TabbedWorkspace.IntegrationTests — STA WPF integration tests for reusable controls and tab synchronization.
- docs — architecture, specifications, and development roadmap.

## Requirements
- .NET 10 SDK
- Windows to build and run the WPF projects
- Visual Studio 2026 or a compatible .NET 10 development environment

## Build and test
From the repository root run:

```powershell
dotnet restore Tarboosh.TabbedWorkspace.sln
dotnet build Tarboosh.TabbedWorkspace.sln --configuration Release
dotnet test Tarboosh.TabbedWorkspace.sln --configuration Release
```

Run the engine demo on Windows:

```powershell
dotnet run --project src/Tarboosh.TabbedWorkspace.Demo
```

Run the consumer MVVM sample on Windows:

```powershell
dotnet run --project samples/TabbedWorkspace.ConsumerSample/TabbedWorkspace.ConsumerSample.csproj
```

## Architecture principles
1. Keep workspace state and UI presentation separate.
2. Transfer tab identity and state, not WPF visual instances.
3. Coordinate windows through a shared workspace manager.
4. Persist workspace layout, not business-document data.
5. Protect tabs with explicit close guards and host confirmation for unsaved changes.
6. Implement floating-window workflows after core tab lifecycle stability.

Embedding guide: [docs/guides/embedding-tabbed-workspace.md](docs/guides/embedding-tabbed-workspace.md). See docs/architecture/overview.md, docs/architecture/decisions/0001-project-scope-and-architecture.md, and docs/architecture/decisions/0002-floating-window-host-lifecycle.md.

## Roadmap
- [x] Repository and solution foundation
- [x] Initial Core tab model, manager, and cross-window coordination
- [x] Initial browser-style WPF tab UI and themes
- [x] Pinning, overflow, shortcuts, and close guard foundation
- [x] Host-level global shortcut routing
- [x] Recently closed tabs and reopen support
- [x] Initial drag-and-drop tab reordering
- [x] Initial floating-window tear-off and host lifecycle
- [x] Cross-window tab-header drop and close-to-primary re-attach
- [x] Explicit per-tab re-attach command; empty floating hosts close automatically
- [x] Initial ChromelessWindow and integrated caption-row tab strip
- [x] Empty tab-strip viewport drop target (append to pinned/unpinned group)
- [ ] Workspace persistence
- [ ] Accessibility, RTL, DPI, and performance hardening

## AI agent context
This repository includes a portable context pack for AI coding assistants:
- [AGENTS.md](AGENTS.md) — repository-wide agent instructions.
- [Project context](.agents/PROJECT_CONTEXT.md) — product goals, scope, and architecture.
- [Current state](.agents/CURRENT_STATE.md) — verified implementation status and next milestone.
- [Changelog](.agents/CHANGELOG.md) and [decision register](.agents/DECISIONS.md).
- [.agents/skills/](.agents/skills/) — focused engineering skills for Core, WPF UI, and .NET quality.

Start with `AGENTS.md` when using a new AI assistant. Keep the context files updated as implementation progresses.
