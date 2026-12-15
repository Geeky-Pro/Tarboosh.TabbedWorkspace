# Changelog

All notable changes to Tarboosh.TabbedWorkspace are documented here.
The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and versions follow [Semantic Versioning](https://semver.org/) as described
in [docs/RELEASE_POLICY.md](docs/RELEASE_POLICY.md).

## [Unreleased]

### Added

- Chrome-style tab strip defaults in the library: light and dark palettes,
  caption and window-button metrics as overridable theme resources, hover
  states, right-side tab separators, and themed context menus.
- Sun/moon theme toggle in the consumer sample.
- Complete usage guide (Arabic) and English usage guide.
- Dual licensing: GPL-3.0-only for open-source use, commercial license for
  proprietary products. Earlier MIT-licensed copies remain under MIT.
- Release and support policy, and this changelog.

### Fixed

- `CanClose=false` no longer vetoes window/workspace shutdown; explicit
  Close All keeps pinned non-closable tabs, browser-style.
- Floating windows inherit the source window size and flow direction.

## [0.2.0-preview.1] — planned first public preview

First preview intended for publication to NuGet.org. The public API may
still change before 1.0; see the release policy.

### Added

- Screen Catalog: register screens once, open any screen with one line
  (`OpenScreenAsync`), with singleton and parameterized document screens.
- Embeddable `TabbedWorkspace` control and `TabbedWindow` top-level façade.
- Drag reorder, tear-off to floating windows, reattach, pinning, recently
  closed history, and unsaved-changes close guards.
- Light/Dark/System/High Contrast themes, Arabic/English UI strings, and
  RTL-aware layout.
- Versioned JSON layout persistence with atomic save and backup recovery.

### Known limitations

- The new-tab (+) button does not yet work in floating windows.
- Closing a floating window returns its tabs to the main window instead of
  closing them.
- `ApplicationHeader` (the application menu) is shown in the main window
  only; floating windows carry the tab strip only.
- Tab open/close animations, many-tabs overflow behavior, and mixed-DPI
  validation are still in progress.

## [0.1.0-preview.1] — internal validation only

Package shape validation build. Produced and verified by CI against a
local feed; never published to NuGet.org.
