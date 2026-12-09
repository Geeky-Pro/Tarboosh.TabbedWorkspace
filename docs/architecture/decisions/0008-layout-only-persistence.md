# ADR 0008: Versioned Layout-Only Workspace Persistence

- Status: Accepted
- Date: 2026-12-04

## Context

Applications need to restore open workspace windows and tabs after restart without serializing business documents, view models, credentials, or WPF visual instances. Window placement must remain independent of WPF types in Core and should recover safely when monitor topology changes.

## Decision

- Store a versioned JSON document with schema version 1.
- Persist only logical window IDs/order, active window, per-window tab IDs/TabKeys/ContentKeys/titles/order/pinned/closable state, active tab, and optional normal window bounds plus maximized state.
- Window bounds use WPF device-independent coordinates as plain Core numeric metadata. Core does not reference WPF.
- Never serialize `WorkspaceTab.State`, dirty business data, live views, arbitrary object graphs, or credentials.
- `WorkspaceLayoutSerializer` captures, validates, serializes, and restores logical state. Consumers may supply a tab factory to rehydrate application-owned state after the layout has been validated.
- Unknown schema versions and invalid IDs/order/active references are rejected with clear errors; schema migrations are added as future versions require them.
- `WorkspaceLayoutFileStore` writes a same-directory temporary file, preserves the previous primary file as `.bak`, and replaces the primary file only after the temporary write completes.
- Load attempts the primary file first and can return a recovered workspace from the backup with a structured result that retains the primary error.
- The WPF UI layer uses `WorkspaceWindowPlacementTracker` to capture and restore bounds, clamp placements to the virtual screen, and fall back to the primary work area when a saved monitor is unavailable.
- `WorkspaceLayoutAutoSave` provides debounced autosave from immutable JSON snapshots and explicit `FlushAsync`; automatic missing-content resolver placeholders remain follow-up work.

## Consequences

- Core remains cross-platform and WPF-independent.
- Applications control how tab state/view models are rehydrated.
- Layout recovery can proceed even when a saved monitor is disconnected.
- Backup recovery is explicit and observable; malformed files are not silently overwritten.
- Schema migrations and debounced autosave remain required before persistence is considered fully production-ready.

## Alternatives considered

1. **Serialize WorkspaceTab.State or view models:** rejected because these may contain business data, service references, credentials, or arbitrary object graphs.
2. **Persist live WPF views:** rejected because visuals are dispatcher-bound and must be recreated per host.
3. **Store bounds only in WPF-specific types in Core:** rejected to preserve Core independence.
4. **Overwrite the only file directly:** rejected because interrupted writes could destroy the last valid layout.
