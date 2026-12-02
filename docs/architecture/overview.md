# Architecture Overview

## Goals
Tarboosh.TabbedWorkspace is a reusable WPF workspace engine with a browser-like tab interaction model. It is intentionally smaller in scope than a general-purpose IDE docking framework.

## Project boundaries
- Tarboosh.TabbedWorkspace: framework-independent models and workspace/tab lifecycle logic.
- Tarboosh.UI: WPF controls, templates, styles, theme dictionaries, and presentation behaviors.
- Demo: executable reference host for manual validation.
- Tests: automated verification of core behavior and future WPF integration.

## Runtime model
A logical workspace can contain one or more logical windows. Each window owns an ordered collection of tab descriptors and one active tab identifier. A shared workspace manager will coordinate tab movement between windows.

The core must not retain WPF Window, FrameworkElement, or other visual instances. The UI layer resolves a tab's content key and state into a view. When a tab moves between windows, the logical tab and its state move; the destination host creates a new view. This avoids violating WPF's single-visual-parent rule.

## Planned components
- WorkspaceManager: owns logical windows and cross-window operations.
- TabManager: owns tab membership, ordering, activation, and lifecycle events per window.
- WindowRegistry: maps logical window identities to presentation hosts.
- WorkspaceHost: WPF host that composes the tab strip and active content.
- TabStrip and TabHeader: browser-style horizontal tab presentation.
- FloatingWindowManager: creates and manages floating WPF windows in a later phase.
- WorkspaceSerializer and WorkspaceRestorer: persist workspace layout metadata only.

## Design constraints
- Horizontal tabs only; vertical tabs are out of scope.
- Floating-window workflows are in scope, but follow core lifecycle stability.
- No docking panels, split-pane layout engine, or IDE-style docking framework.
- Light and Dark themes are first-class.
- RTL layout and interaction must be tested explicitly.
- Closing a tab may require an asynchronous guard when unsaved changes exist.
- Workspace persistence must not serialize business data or live view instances.
