# ADR 0005: Async Content Resolution and Per-Host Lifetime

- Status: Accepted
- Date: 2026-12-04

## Context

The initial embeddable `TabbedWorkspace` presents `WorkspaceTab.State` directly through a WPF `ContentPresenter`. That is useful for simple data-template hosts, but production consumers also need asynchronous view creation, loading/error feedback, cancellation, and a precise lifetime contract. Floating-window transfer must not move an existing WPF visual to another host.

## Decision

### Resolver boundary

- Add `IWorkspaceContentResolver` to the WPF UI assembly, not Core.
- The resolver receives a `WorkspaceContentRequest` containing the logical `WorkspaceTab`, optional `WorkspaceWindowId`, and the owning WPF `HostDispatcher` so view creation can respect dispatcher affinity.
- It returns `WorkspaceContentResolution`, containing the content object and an explicit `WorkspaceContentOwnership`.
- The resolver is asynchronous and receives a cancellation token.
- Resolvers creating WPF visuals after asynchronous work must marshal creation to `HostDispatcher`.
- When no resolver is configured, the control preserves the existing behavior and presents `WorkspaceTab.State`.
- A workspace-scoped Screen Catalog resolver binds one catalog reference for the workspace lifetime. Every host sharing that `WorkspaceManager` uses that same reference; replacing it after resolver creation is rejected so opening, restore, state ownership, and header metadata cannot diverge (ADR 0013).

### Ownership

- `Consumer` is the default ownership: the host must never dispose the returned object.
- `Host` means the control releases the object when its lifetime ends. It calls `IAsyncDisposable.DisposeAsync` when available, otherwise `IDisposable.Dispose`.
- Disposal failures are surfaced through `ContentDisposalFailed`; they do not corrupt logical tab state.
- A resolver should return a distinct WPF visual per host. The library does not reparent or transfer visuals.

### Retention

- `WorkspaceContentCachePolicy.None` is the default. The active tab is resolved when activated; host-owned content is released when another tab becomes active.
- `WorkspaceContentCachePolicy.PerHost` retains each resolved result in a cache owned by that specific `TabbedWorkspace` control. A tab removal, host unload, resolver change, cache-policy change, or manager replacement releases the corresponding host-owned content.
- The per-host cache is not shared across controls or windows. A cross-window transfer therefore causes the source host to release its content and the destination host to resolve its own content.
- Logical state and consumer-owned view models remain the application's responsibility and can be retained in `WorkspaceTab.State`.

### Async safety and feedback

- A new activation cancels the previous in-flight resolution.
- A completion is accepted only if its request is still current and the same tab remains active in the same manager.
- Active-resolution matching, cancellation, and per-host cache entries use `WorkspaceTab` object identity, not `WorkspaceTab.Id`; a delayed notification for a removed tab must not affect a replacement instance that reuses its ID.
- Stale host-owned results are released instead of being displayed.
- `LoadingContent` and `ErrorContent` provide simple default placeholders and can be replaced by the consumer.
- Resolver exceptions are reported with the affected tab through `ContentResolutionFailed`.

## Consequences

- Existing consumers remain compatible: without `ContentResolver`, `SelectedContent` continues to expose `WorkspaceTab.State`.
- The UI assembly now owns resolver orchestration, cancellation, host-local caching, and disposal; Core remains WPF-independent.
- `PerHost` caching can retain memory until the tab is removed or the host unloads, so it is opt-in.
- Consumers must choose ownership deliberately. Returning consumer-owned objects avoids accidental disposal of application services or shared view models.
- The current contract does not automatically create views from a service container; consumers implement the resolver and decide how `ContentKey` maps to views.

## Alternatives considered

1. **Store resolved views in Core tabs:** rejected because it would couple Core to WPF and break cross-window visual ownership.
2. **Always cache content globally by tab ID:** rejected because different windows require distinct WPF visuals and independent host lifetimes.
3. **Always dispose resolved content:** rejected because consumers may return shared or application-owned view models.
4. **Use only synchronous templates:** rejected because production view creation may require asynchronous I/O or dependency resolution.
