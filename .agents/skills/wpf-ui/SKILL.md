---
name: wpf-ui
description: Implement the WPF presentation layer for Tarboosh.TabbedWorkspace, including tab controls, templates, themes, input behavior, RTL, accessibility, and host integration.
---

# WPF UI Skill

Use this skill for work under `src/Tarboosh.UI` and the WPF demo.

## Boundaries
- WPF controls and visual objects belong in `Tarboosh.UI`, never in the Core project.
- UI resolves a logical tab's `ContentKey` and state into a view through an explicit host/application integration contract.
- Do not store live views in Core tab descriptors.
- Do not reparent one WPF visual into multiple windows. Recreate/resolve the destination view when logical tabs move.
- Keep the demo as a reference host, not as the place where reusable library behavior is implemented.

## Product behavior
- Horizontal tab strip only.
- Browser-style interactions with original Tarboosh styling; do not copy proprietary assets or exact UI.
- Light and Dark themes are first-class.
- Pinned and modified states must be visually distinguishable.
- Overflow must preserve access to every tab and the active tab.
- Context menus and keyboard/mouse behavior should be discoverable and consistent.
- Drag/drop should provide clear feedback and recover safely from cancellation.

## WPF quality
- Use resource dictionaries and reusable styles/templates.
- Avoid code-behind for reusable business behavior; code-behind is acceptable for view-specific UI coordination.
- Respect WPF dispatcher/thread-affinity rules.
- Handle keyboard focus, automation properties, and accessible names.
- Test RTL mirroring and interaction direction; do not assume FlowDirection alone solves all behavior.
- Validate DPI scaling, resizing, multi-monitor placement, and window activation.
- Keep theme switching dynamic; avoid hard-coded colors scattered across templates.

## Implementation sequence
Do not start full UI work until the Core contracts are sufficiently stable. Build the tab strip incrementally: design tokens/themes, header template, strip layout, active content host, overflow, menus, then interactions.
