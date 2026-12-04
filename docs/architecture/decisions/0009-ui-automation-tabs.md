# ADR 0009: UI Automation Contract for Tabs

- Status: Accepted
- Date: 2026-12-04

## Context

The browser-style WPF controls need meaningful roles and activation semantics for assistive technology. Automation names on individual buttons are not sufficient to describe the tab collection or expose tab activation.

## Decision

- Expose the horizontal tab collection as a UI Automation `Tab` control through a dedicated `TabStripAutomationPeer`.
- Expose each tab header as a UI Automation `TabItem` through `TabHeaderAutomationPeer`.
- The tab item name is derived from the current tab title, so renaming a tab updates its accessible name.
- Expose the tab header's `Invoke` pattern; invoking a tab uses the same activation event path as pointer interaction.
- Keep close, overflow, new-tab, and window commands as independently named button controls, with built-in English fallback labels and optional localized resource overrides.
- Core remains unaware of UI Automation and WPF.

## Consequences

- Screen readers can identify the tab strip and tab items and invoke a tab to activate it.
- Button commands retain their own automation names and interaction behavior.
- Selection-item pattern semantics, full keyboard-only navigation audit, high-contrast verification, and assistive-technology manual testing remain part of later accessibility hardening.

## Alternatives considered

1. **Rely only on AutomationProperties.Name on buttons:** rejected because it does not provide tab and tab-strip roles or a tab activation pattern.
2. **Add UI Automation references to Core:** rejected because accessibility presentation belongs to the WPF layer.
