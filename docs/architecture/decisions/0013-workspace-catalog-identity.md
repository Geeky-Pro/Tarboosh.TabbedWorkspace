# ADR 0013: Workspace ScreenCatalog Identity

- Status: Accepted
- Date: 2026-12-11

## Context

`CatalogContentResolver` is shared per `WorkspaceManager` and owns tab-to-registration bindings, restore coordination, and state-lifetime tracking. Replacing the resolver's catalog while a workspace is active can split host behavior: an embedded host's tab strip may retain the old catalog while screen opening and persisted-tab restoration use the new one. Existing tab bindings also refer to registrations from the original catalog.

## Decision

1. Every host participating in one `WorkspaceManager` uses the exact same `ScreenCatalog` instance.
2. Creation of the workspace's `CatalogContentResolver` fixes that catalog reference for the resolver's lifetime. Attempts by an embedded host or primary `TabbedWindow` to replace it fail with `InvalidOperationException`; the host's property value is rolled back and no resolver, view, restore, or icon configuration is switched.
3. The catalog object remains mutable through its registration API. Adding registrations to the same instance is supported; separate `WorkspaceManager` instances may share that catalog while keeping independent resolvers and lifetimes.
4. Manually composed hosts must be configured with the shared catalog before they join a workspace that already has a resolver. Floating hosts inherit the primary host's catalog.

## Consequences

- Header icon lookup, registration-based opening, and restored-tab reconstruction remain aligned across hosts.
- Consumers can still register screens after a workspace has begun using the catalog, but cannot swap that workspace to another catalog instance.
- This is a deliberate pre-1.0 behavioral constraint on changing `ScreenCatalog` after resolver initialization; the failure is explicit rather than allowing hosts to silently diverge.

## Alternatives considered

1. **Propagate a replacement to every host and resolver.** Rejected because existing tab bindings and in-flight restore/state-lifetime operations would need coordinated rebinding, while arbitrary embedded hosts are not centrally discoverable.
2. **Allow each host to change independently.** Rejected because icons, screen opens, and restores could observe different definitions in one workspace.
