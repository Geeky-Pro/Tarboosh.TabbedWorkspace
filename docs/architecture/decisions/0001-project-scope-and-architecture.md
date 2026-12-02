# ADR 0001: Project Scope and Architecture

- Status: Accepted
- Date: 2026-12-03

## Context
The host business application needs a modern tabbed workspace similar to a desktop browser. A full docking framework would introduce capabilities and complexity that are not required.

## Decision
Build an independent custom WPF component using C# and .NET 10.

The experience will use horizontal browser-style tabs, with custom Tarboosh styling and Light/Dark themes. Floating windows are required, including tear-off, re-attach, and merging tabs between windows. Vertical tabs, docking panels, and split layouts are excluded.

The solution is divided into a framework-independent core, a WPF UI library, a standalone demo, and automated test projects.

## Consequences
- Core workspace state remains independent from WPF visual objects.
- Moving a tab transfers its logical identity and state; the destination window creates its own view.
- A shared workspace manager coordinates logical windows.
- Floating-window behavior is deferred until tab lifecycle and drag/reorder behavior are stable.
- Persistence stores workspace layout metadata, not application document data.
- RTL, accessibility, DPI scaling, and multi-monitor behavior are explicit hardening requirements.
