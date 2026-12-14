# ADR 0007: Workspace Tab Identity, Duplicate Policy, and Atomic Shutdown

- Status: Accepted
- Date: 2026-12-04

## Context

The engine distinguishes tab instances by `WorkspaceTab.Id`, but applications also need a stable logical key for single-instance screens/documents. Active-tab fallback behavior is currently fixed. Closing several tabs or a group of workspace windows must not partially close state when a later unsaved-change prompt is declined.

## Decision

### Identity and duplicate opens

- Keep `WorkspaceTab.Id` as the identity of one tab instance.
- Add `WorkspaceTab.TabKey` as the logical identity used for workspace-wide duplicate handling. It defaults to `Id`, preserving current multi-instance behavior unless the consumer supplies a shared key.
- `WorkspaceManager.OpenTab` is the workspace-level entry point for duplicate policies and returns a typed `WorkspaceTabOpenResult`.
- `DuplicatePolicy` supports `AllowMultiple` (default), `ActivateExisting`, and `RejectDuplicate`.
- Direct `TabManager.Add` remains a local, low-level operation and does not perform workspace-wide key lookup. Consumers requiring single-instance semantics must use `WorkspaceManager.OpenTab`.
- Cross-window transfers do not create a new instance. When a destination already contains the same TabKey and the policy is restrictive, the transfer is rejected; `ActivateExisting` activates the destination match.

### Active-tab removal

- `TabManager.ActiveTabRemovalBehavior` supports `Next`, `Previous`, `First`, `MostRecentlyUsed`, and `None`.
- `Next` is the default and preserves the existing adjacent-tab behavior, falling back to the previous tab when the removed tab was last.
- MRU ordering is tracked by the Core manager and only references currently open tab IDs.

### Atomic close orchestration

- `TabManager.CloseAllAsync`, `WorkspaceManager.CloseWindowAsync`, and `WorkspaceManager.CloseAllWindowsAsync` use a prepare/validate/commit/publish sequence.
- The intended tab/window set is snapshotted before prompting. Every required unsaved-change guard must approve, cancellation is observed, and membership plus operation-specific eligibility is revalidated after awaits.
- No collection is mutated until all guards and all revalidation checks pass. Workspace-wide close commits every manager before publishing removal events.
- Observer exceptions are aggregated after the logical state transition; they do not roll back or partially apply the committed close.
- `CanClose` governs tab-level close affordances and individual close requests only; it never vetoes closing a logical window or shutting down the workspace.
- Explicit `TabManager.CloseAllAsync` follows browser-style semantics: it closes eligible tabs and leaves tabs with `CanClose=false` (including pinned tabs) open. Those retained tabs are not part of that command's dirty-change prompts because the command does not discard them.
- `WorkspaceManager.CloseWindowAsync` and `CloseAllWindowsAsync` are shutdown operations: they include every tab regardless of `CanClose`, and run the unsaved-change guard for every dirty tab, including non-closable/pinned tabs. A declined prompt or cancellation aborts the entire shutdown without mutation.
- `WorkspaceManager` forwards per-window tab add/remove/activation/order changes as workspace-wide events and unsubscribes those forwarders when a logical window is removed. The public events are `TabOpened`, `TabClosed`, `TabActivated`, and `TabOrderChanged`, alongside the existing window and transfer events.

## Consequences

- Applications can use one stable TabKey across hosts without forcing all tabs to share an instance ID.
- Existing code that uses TabManager directly retains its current semantics.
- Consumers can select a browser-like active-tab fallback policy.
- A declined guard, cancellation, or stale snapshot leaves the original tab/window collections unchanged.
- Observer failures are observable while preserving committed logical state.

## Alternatives considered

1. **Use ContentKey as the duplicate key:** rejected because multiple logical documents may share the same view type/content key.
2. **Replace tab IDs with logical keys:** rejected because multiple tab instances may refer to the same logical item under AllowMultiple.
3. **Close tabs sequentially as guards pass:** rejected because later cancellation could leave a partially closed window/workspace.
4. **Make direct TabManager.Add search every workspace:** rejected because a per-window manager should remain a local Core primitive; workspace-wide policy belongs to WorkspaceManager.OpenTab.
