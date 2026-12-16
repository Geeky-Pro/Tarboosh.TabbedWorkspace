# ADR 0006: Theme Tokens, System Appearance, and Localization Resources

- Status: Accepted
- Date: 2026-12-04

## Context

The WPF controls currently consume a small set of DynamicResource brushes, but the token contract is undocumented and consumers have no consistent custom-theme entry point. Theme switching supports only Light and Dark. Control tooltips and context-menu labels are embedded in XAML/code, making Arabic and other localization difficult.

## Decision

- Keep all presentation resources in the WPF UI assembly; Core remains framework-independent.
- Publish stable `Workspace.*` DynamicResource keys for semantic colors and tab geometry. Controls consume tokens rather than hard-coded visual values where customization is expected. The built-in Light and Dark palettes use coordinated neutral surfaces with a blue accent; application controls may use `Workspace.AccentForeground`, `Workspace.AccentHover`, `Workspace.AccentPressed`, and `Workspace.InputSurface` for readable, theme-aware input and action states.
- Support `WorkspaceTheme.Light`, `Dark`, `System`, and `HighContrast` through `ThemeManager.ApplyTheme`.
- System mode honors Windows High Contrast first; otherwise it selects Light/Dark from the operating-system window color.
- Support consumer-defined token overrides through `ThemeManager.ApplyCustomTheme`, which merges a selected built-in base theme followed by the consumer dictionary.
- Keep localization separate from visual themes. `LocalizationManager.ApplyLanguage` merges English or Arabic string resources; consumers may supply additional dictionaries for other languages.
- Arabic resource selection does not silently change the host window's `FlowDirection`; applications explicitly choose RTL/LTR at their window or control boundary.
- Use DynamicResource references for UI labels so changing the language dictionary updates existing controls and context menus.

## Consequences

- Consumers can customize semantic colors and tab geometry without replacing control logic.
- High Contrast uses system colors rather than the branded palette.
- Theme and language can be changed independently at runtime.
- Applications remain responsible for setting `FlowDirection`, date/number formatting, and application-specific translations.
- New public resource keys become compatibility surface and should be documented and versioned carefully.

## Alternatives considered

1. **Hard-code palette and labels in each control:** rejected because it prevents coherent customization and localization.
2. **Couple language to theme:** rejected because language and appearance are independent concerns.
3. **Automatically force RTL for Arabic resources:** rejected because resource language does not necessarily determine an application's layout direction.
