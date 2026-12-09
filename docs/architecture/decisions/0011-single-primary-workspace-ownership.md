# ADR 0011: Single-Primary Workspace Ownership

- Status: Accepted

- Date: 2026-12-09

## Context

ADR 0002 established that `FloatingWindowManager` maps logical workspace windows to WPF hosts and that applications "must register one primary WPF host". That assumption was never written down as an explicit ownership contract, and nothing enforces it.

The public-API productization work (PR #3) added the `TabbedWindow` façade, which can either create its own `WorkspaceManager` (standalone mode) or accept a shared one (injected mode). A reproduction test added during the P0 review proved the assumption is load-bearing:

- Two independent `TabbedWindow` primaries share one `WorkspaceManager`.
- A tab is torn off from the first primary into a floating window.
- The second primary is closed.
- Result: `workspaceManager.Windows` is empty and the floating window is gone, while the first primary is still visible — a live window whose workspace registry has been emptied underneath it.

The failure is silent and unrecoverable for the surviving window. No current consumer — including the Tarboosh accounting desktop application — has a scenario that needs two independent primaries sharing one manager: the real product shape is one main window plus its subordinate floating windows.

## Decision

### The contract

1. **One `WorkspaceManager` owns exactly one primary host.** A primary host is the single registered primary `TabbedWindow` (or the single primary window registered with `FloatingWindowManager`). The manager additionally owns any number of floating hosts created through that primary's `FloatingWindowManager`.

2. **Floating hosts are not primaries.** They are created only through the `FloatingWindowManager` factory, follow the tear-off / merge / close-to-primary lifecycle of ADR 0002, and never register as primaries.

3. **Violations fail fast.** Registering a second primary for a manager that already has one — directly, or by injecting that manager into a second `TabbedWindow` — throws `InvalidOperationException` at registration time with a message naming this contract. Silent acceptance followed by lifecycle corruption is not permitted.

4. **Multiple independent primaries in one process use separate workspaces.** Each primary gets its own `WorkspaceManager`. Cross-workspace tab transfer is out of scope for this contract; tabs move freely only inside one workspace (primary + its floating hosts).

5. **Standalone `TabbedWindow` is unaffected.** A façade that creates its own manager trivially satisfies the contract.

### Enforcement and tests

- The guard lives at the registration points: `FloatingWindowManager.RegisterPrimaryWindow` and the `TabbedWindow` injected-manager attach path. Core stays WPF-free; no `WorkspaceManager` API changes are required.
- The P0 reproduction test is converted into contract tests: a second-primary registration attempt throws, and single-primary lifecycle behaviour (tear-off, merge, close-to-primary, shutdown) is unchanged.
- The public API documentation and `CURRENT_STATE.md` state the contract and drop the shared-manager case from known limitations, replacing it with a reference to this ADR.

## Consequences

- Lifecycle ownership is predictable: closing the primary ends its workspace; closing a floating host never touches another host's registry.
- PR #3 is unblocked toward a preview merge once the guard and contract tests land; the remaining release gates (accessibility, mixed-DPI, performance) are unaffected.
- Existing consumers are unaffected: the demo, the package consumer sample, and the accounting trial shell all use one primary per manager.
- This is a deliberate pre-1.0 breaking clarification: any (unsupported) code that silently shared one manager between primaries now gets an explicit exception instead of corrupted state.
- Chrome-style peer windows sharing one workspace are not supported under this contract. If a real consumer scenario appears, multi-primary ownership returns as a new ADR with per-primary floating-window ownership and reference-counted lifecycle — it is not added speculatively now.

## Alternatives considered

1. **Support multiple primaries sharing one manager:** rejected for now because it requires per-primary floating-window ownership, reference-counted shutdown semantics, and a defined cross-primary transfer policy — a redesign with no consumer scenario behind it, which would delay the preview release.

2. **Document the limitation without enforcing it:** rejected because the failure mode is silent state corruption (a visible window with an emptied manager), the worst outcome a library can ship. An unenforced warning does not protect consumers.

3. **One global `WorkspaceManager` per process:** rejected because it prevents legitimate multi-workspace applications (one manager per primary) and harms test isolation.
