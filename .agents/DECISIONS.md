# Decision Register

This file indexes durable project decisions. Full rationale belongs in numbered ADR files under `docs/architecture/decisions/`.

## Accepted
| ID | Decision | Status | Source |
|---|---|---|---|
| ADR-0001 | Custom .NET 10 WPF tabbed workspace; horizontal browser-style tabs; Core/UI separation; no docking/split layouts; layout-only persistence | Accepted | [ADR 0001](../docs/architecture/decisions/0001-project-scope-and-architecture.md) |
| ADR-0002 | Floating WPF hosts are registered by a UI-layer manager; tear-off and cross-window transfer move logical tab state only; closing a floating host reattaches tabs to primary | Accepted | [ADR 0002](../docs/architecture/decisions/0002-floating-window-host-lifecycle.md) |
| ADR-0003 | Live tab drag uses a WPF pointer-tracked session, logical-only transfer, preview-before-commit, safe rollback, and host-inherited RTL layout semantics | Accepted | [ADR 0003](../docs/architecture/decisions/0003-live-tab-drag-and-rtl.md) |
| ADR-0004 | Public API uses an embeddable WPF control as the primary entry point, an optional Window façade, and an adapter between consumer-owned MVVM items and the existing Core engine | Accepted | [ADR 0004](../docs/architecture/decisions/0004-public-api-composition-and-mvvm.md) |
| ADR-0005 | Async content resolution belongs to the WPF host, with explicit consumer/host ownership and opt-in per-host caching; transferred tabs resolve fresh content in the destination host | Accepted | [ADR 0005](../docs/architecture/decisions/0005-content-resolution-and-host-lifetime.md) |
| ADR-0006 | Stable DynamicResource tokens, independent Light/Dark/System/High Contrast/Custom themes, and independently switchable English/Arabic resources | Accepted | [ADR 0006](../docs/architecture/decisions/0006-theme-tokens-and-localization.md) |
| ADR-0007 | Separate tab instance ID from logical TabKey; workspace duplicate policies; configurable active-tab fallback; atomic two-phase tab/window/workspace close | Accepted | [ADR 0007](../docs/architecture/decisions/0007-workspace-identity-and-lifecycle.md) |
| ADR-0008 | Versioned JSON layout-only persistence, Core serializer/restore, atomic file store with backup recovery, and WPF monitor-aware placement tracking | Accepted | [ADR 0008](../docs/architecture/decisions/0008-layout-only-persistence.md) |
| ADR-0009 | WPF UI Automation exposes the tab strip as Tab and each header as an invokable TabItem, while Core remains automation-independent | Accepted | [ADR 0009](../docs/architecture/decisions/0009-ui-automation-tabs.md) |
| ADR-0010 | Separate Core/WPF NuGet preview packages with Windows pack validation only; no publishing or license selection without owner approval | Accepted | [ADR 0010](../docs/architecture/decisions/0010-nuget-preview-packaging.md) |
| ADR-0011 | Single-primary workspace ownership: one `WorkspaceManager` serves one primary host plus its floating hosts; multiple independent primaries use separate managers; second-primary registration must fail fast | Accepted | [ADR 0011](../docs/architecture/decisions/0011-single-primary-workspace-ownership.md) |
| ADR-0012 | Screen Catalog in Tarboosh.UI: screens registered once (key, title, shareable icon, factory, duplicate policy) and opened with one `OpenAsync` call; metadata lives in the catalog, document identity is explicit and restorable, Core stays WPF-free with no icon member | Accepted | [ADR 0012](../docs/architecture/decisions/0012-screen-catalog-and-one-line-opening.md) |
| ADR-0013 | One ScreenCatalog reference per WorkspaceManager resolver lifetime; mismatched host replacements fail and roll back | Accepted | [ADR 0013](../docs/architecture/decisions/0013-workspace-catalog-identity.md) |

## Explicit constraints
- Do not introduce vertical tabs, docking panels, or split layouts.
- Do not transfer live WPF visual instances between windows.
- Do not serialize business-document data.
- Do not add or change license files without the owner's explicit decision.
- Consumer-owned `ItemsSource` collections must not be silently treated as library-owned collections.
- Do not share one `WorkspaceManager` between multiple independent primary hosts (ADR 0011).
- Do not add a second tab/lifecycle engine for the Screen Catalog; it composes Core primitives and keeps tab state in Core only (ADR 0012).

## How to record a decision
1. Identify whether the choice has long-term architectural or product impact.
2. Discuss alternatives and trade-offs.
3. Obtain project-owner approval for changes to product scope or accepted constraints.
4. Add the next sequential ADR under `docs/architecture/decisions/`.
5. Update this register and the project context if the decision changes scope or architecture.
6. Do not silently rewrite an accepted ADR; supersede it with a new ADR and link both.


> License update (2026-12-15, maintainer decision): dual license — GPL-3.0-only for open-source use, paid commercial license for proprietary products (see `LICENSE.md` / `COMMERCIAL-LICENSE.md`). Replaces MIT for future releases; already-released MIT copies stay MIT.
