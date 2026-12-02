# Tarboosh.TabbedWorkspace

A custom, modern browser-style tabbed workspace engine for WPF applications.

**Status: Early development — Foundation phase.** APIs may evolve until the first stable release.

## Product direction
- Horizontal browser-style tabs; vertical tabs are out of scope.
- Custom Tarboosh design system with Light and Dark themes.
- Tab activation, closing, pinning, reordering, overflow, and context menus.
- Keyboard and mouse interactions.
- Floating windows: tear-off, re-attach, and cross-window tab merging.
- RTL-aware presentation and interaction.
- Workspace layout persistence, excluding business-document data.

IDE-style docking panels and split-pane layouts are intentionally out of scope.

## Solution structure
- src/Tarboosh.TabbedWorkspace — framework-independent workspace state and behavior.
- src/Tarboosh.UI — WPF controls, styles, and themes.
- src/Tarboosh.TabbedWorkspace.Demo — standalone WPF demonstration app.
- tests/Tarboosh.TabbedWorkspace.Tests — core unit tests.
- tests/Tarboosh.TabbedWorkspace.IntegrationTests — WPF integration tests.
- docs — architecture, specifications, and development roadmap.

## Requirements
- .NET 10 SDK
- Windows to build and run the WPF projects
- Visual Studio 2026 or a compatible .NET 10 development environment

## Build and test
From the repository root run: dotnet restore, dotnet build, and dotnet test.

Run the demo on Windows:
dotnet run --project src/Tarboosh.TabbedWorkspace.Demo

## Architecture principles
1. Keep workspace state and UI presentation separate.
2. Transfer tab identity and state, not WPF visual instances.
3. Coordinate windows through a shared workspace manager.
4. Persist workspace layout, not business-document data.
5. Protect tabs with unsaved changes through explicit close guards.
6. Implement floating-window workflows after core tab lifecycle stability.

See docs/architecture/overview.md and docs/architecture/decisions/0001-project-scope-and-architecture.md.

## Roadmap
- [x] Repository and solution foundation
- [x] Initial core tab model and manager
- [ ] Browser-style WPF tab UI
- [ ] Pinning, overflow, shortcuts, and close guards
- [ ] Drag-and-drop interactions
- [ ] Floating windows and cross-window transfers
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
