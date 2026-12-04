## 2026-12-04 — Public API Productization Kickoff

### Added
- Added `docs/specifications/product-requirements-and-public-api.md` as the product requirements and consumer-facing API baseline for the reusable WPF library.
- Added ADR-0004 defining an embeddable `TabbedWorkspace` control as the primary public entry point, with an optional `TabbedWindow` façade.
- Recorded the consumer-owned ItemsSource adapter boundary and preserved the existing Core `TabManager` as the lifecycle source of truth.
- Defined requirements for identity/TabKey, content resolution and retention, asynchronous close orchestration, DynamicResource theming, RTL/localization/accessibility, JSON layout persistence, and NuGet release gates.
- Updated project context, decision index, and roadmap to reflect productization phases.

### Architecture constraints
- Do not force consumer view models to inherit from a library base class.
- Do not silently take ownership of consumer-bound collections.
- Do not transfer or reparent live WPF visuals between windows.
- Keep business document data out of persistence.
- Do not alter licensing as part of productization.

### Validation
- Documentation and repository state were inspected on the `main` branch before creating this work branch.
- No source implementation or tests were changed in this kickoff milestone.
- No build or test was run; this commit contains documentation only.

