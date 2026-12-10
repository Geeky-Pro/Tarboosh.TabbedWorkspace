# Screen Catalog — Public API Design

- Status: Approved for implementation
- Date: 2026-12-09
- Implements: ADR 0012 (Screen Catalog and One-Line Screen Opening)
- Builds on: ADR 0005 (content resolution and host lifetime), ADR 0007 (workspace identity), ADR 0008 (layout-only persistence), ADR 0011 (single-primary ownership)
- Design baseline: `feature/public-api-productization` after PR #3 was merged; implementation is planned as additive work over the current preview surface. No Core type gains an icon or catalog member.
- Repository home (on approval): `docs/development/screen-catalog-public-api-design.md`.

Every "verified" statement below was checked against the branch source at `c0bfd91` (2026-12-09). Proposed additions are marked **[new]**; everything else already exists.

## 1. What already exists (verified)

| Primitive | Fact |
|---|---|
| `WorkspaceManager.OpenTab(windowId, tab, index?, activate)` | Synchronous; returns `WorkspaceTabOpenResult` with `WorkspaceTabOpenStatus { Added, ActivatedExisting, Rejected }`. Duplicate search is workspace-wide (all windows, incl. floating). |
| `DuplicateTabPolicy` | Core enum `{ AllowMultiple, ActivateExisting, RejectDuplicate }`, exposed as a **manager-wide** property `WorkspaceManager.DuplicatePolicy` (default `AllowMultiple`). There is **no per-call policy parameter** today — see §7 gap G1. |
| Key comparison | `WorkspaceManager` compares window IDs, tab IDs, and `TabKey`s with `StringComparison.Ordinal` throughout. The catalog adopts Ordinal for screen keys as the documented contract — verified, no code change needed. |
| `WorkspaceTab` | Ctor `(id, title, contentKey, state = null, isPinned = false, canClose = true, tabKey = null)`; `TabKey` falls back to the instance `Id` when not supplied; `Title` is settable and `Rename(string)` exists; `State` is a settable `object?`. |
| `IWorkspaceContentResolver` (`Tarboosh.UI.Content`) | `ValueTask<WorkspaceContentResolution> ResolveAsync(WorkspaceContentRequest request, CancellationToken)`. The request carries the `WorkspaceTab`, the host window ID, and the host `Dispatcher` — never a visual. `WorkspaceContentResolution` carries the content plus `WorkspaceContentOwnership { Consumer, Host }`. Failures surface through the existing resolution-failed event on the host control. |
| Host surface | `TabbedWindow` (a `ChromelessWindow`) exposes `WorkspaceManager`, `WorkspaceWindow`, `TabManager`, `Workspace` (the composed control), `FloatingWindowManager`, `ContentResolver`, `ContentCachePolicy { None, PerHost }`, `ApplicationHeader`/`ApplicationToolbar`, and the ItemsSource surface. The composed control exposes the same resolver surface plus `ConfirmUnsavedChangesAsync` (`Func<WorkspaceTab, CancellationToken, ValueTask<bool>>`). |
| Persistence (ADR 0008) | Layout documents store tab `Id`/`TabKey`/`ContentKey`/order/pinned/closable and window placement; `State` is never serialized; consumers rehydrate via a tab factory. |
| Header | `TabHeader` renders through `ItemTemplate`/`ItemTemplateSelector`; there is **no icon slot** in the default header presentation today — see §7 gap G2. |

## 2. Shape of the addition

Three pieces, all in `Tarboosh.UI`:

1. **`ScreenCatalog`** **[new]** — application-level registry of screen definitions (ADR 0012 clarification: definitions only, never tab state). One catalog may serve several independent workspaces (ADR 0011); each host binds the catalog it opens screens from.
2. **Host integration** **[new]** — `TabbedWindow.ScreenCatalog` (a default catalog is created when none is supplied; a shared catalog can be injected explicitly for multi-workspace apps) and a `ScreenCatalog` dependency property + `OpenScreenAsync` on the composed control. Floating hosts never create their own catalog: they use the catalog of the workspace they belong to. `OpenScreenAsync` always opens into the calling host's own workspace window; duplicate detection remains workspace-wide through Core, so opening from a floating window follows the same policies (ADR 0012 test list).
3. **`CatalogContentResolver`** **[new]** — an `IWorkspaceContentResolver` that resolves tabs whose `ContentKey` matches a registration by invoking the registration's view factory, and delegates every other tab to an optional inner resolver (so catalog and hand-wired resolvers coexist in one app).

The consumer-facing call from ADR 0012 keeps its shape (final names subject to this review):

```csharp
await window.OpenScreenAsync("company-info");            // on TabbedWindow, forwarded to its control
await floatingHostControl.OpenScreenAsync("sales-invoice", new InvoiceParameters(279));
```

## 3. Registration model

```csharp
public sealed class ScreenRegistration
{
    public required string Key { get; init; }              // Ordinal-compared, unique per catalog
    public string ContentKey { get; init; }                // defaults to Key
    public string? Title { get; init; }                    // fixed title, or…
    public Func<object?, string>? TitleSelector { get; init; } // …computed from parameters
    public ScreenIcon? Icon { get; init; }
    public DuplicateTabPolicy? DuplicatePolicy { get; init; }  // null = workspace default wins
    public bool IsPinned { get; init; }
    public bool CanClose { get; init; } = true;
    public bool IsRestorable { get; init; } = true;
    public Func<object?, object?>? StateFactory { get; init; }         // parameters -> document state (once, at first open)
    public Func<ScreenRestoreContext, CancellationToken, ValueTask<object?>>? RestoreState { get; init; } // stored TabKey -> state, for restored tabs (async: may query a database/API)
    public ScreenStateOwnership? StateOwnership { get; init; }  // null = infer from the state's source (§3/§5); an explicit value always wins
    public required Func<ScreenContentContext, object> ViewFactory { get; init; } // state -> view, per host
}
```

Registration entry points on `ScreenCatalog`:

```csharp
void Register(ScreenRegistration registration);                       // untyped, throws on duplicate key
void RegisterScreen<TView>(string key, Action<ScreenRegistrationBuilder> configure) where TView : FrameworkElement, new();
void RegisterScreen<TParameters, TView>(string key, Action<ScreenRegistrationBuilder<TParameters>> configure);
```

The typed overloads type the parameters, `TitleSelector`, `TabKeySelector`, `StateFactory`, and `ViewFactory` delegates; they build the same untyped `ScreenRegistration` underneath (ADR 0012, typed-registration clarification).

**ScreenKey vs ContentKey.** `Key` identifies the registration; `ContentKey` identifies the content the tab carries into Core and the persistence layer. The shared catalog holds **definitions only** — it never records anything about open tabs (ADR 0012). The tab-ID → registration binding for opened tabs lives in the **per-workspace** `CatalogContentResolver` (tab IDs are unique within one workspace, not across an application), so lookup is unambiguous even if two screens share a view. `ContentKey` lookup is needed only for *restored* tabs (new session, empty binding), so the catalog enforces **`ContentKey` uniqueness across registrations** at registration time (duplicate → throw). Two screens that share one view type simply register distinct content keys whose factories return the same view type.

**Document identity.** A parameterized registration supplies `TabKeySelector : Func<TParameters, string>`. Contract (ADR 0012 + reviews): the selector's output must be stable for the same document, unique within the workspace, derived only from immutable identity, and reconstructible after restore. Without a selector, every parameterized open creates a fresh tab with a unique tab key (`AllowMultiple` semantics for that call) — never a guessed merge.

**Effective duplicate policy (precedence, resolved in the catalog — Core semantics are not reinterpreted).** `WorkspaceManager.DuplicatePolicy` defaults to `AllowMultiple` and Core offers no way to distinguish a consumer-set value from the default, so the catalog resolves the per-call override as follows, first match wins: (1) `ScreenRegistration.DuplicatePolicy` when set; (2) for singleton screens (no parameters), `ActivateExisting`; (3) otherwise, no override — the workspace manager's policy applies as-is. Parameterized screens without a `TabKeySelector` always open with a fresh unique key, regardless of policy. **Consequence, stated plainly:** under tier (2) a singleton's `ActivateExisting` default wins over the workspace manager's policy (even an explicitly set `RejectDuplicate`) unless the registration overrides it — this is the catalog's screen-level default doing exactly what ADR 0012's "screen-level policy beats the workspace default" prescribes. Distinguishing a consumer-set workspace policy from the Core default (so the former could outrank tier 2) would require a Core change; it is deliberately deferred as a rare case not worth the added surface now.

**Parameters without a `StateFactory`.** The tab's `State` is `StateFactory(parameters)` when a factory is registered; otherwise the parameters object itself becomes `State`; with neither, `State` is `null`. Parameters are never stored in a catalog-side store.

**Effective state ownership is determined by source, unless declared.** An explicit `ScreenRegistration.StateOwnership` always wins. When it is `null`, ownership is inferred from how the state was produced: created by `StateFactory` → `Library`; adopted directly from the caller's parameters → `Consumer` (the library must never dispose an object the caller handed it, e.g. a ready view-model inside the parameters); produced by `RestoreState` → `Library`. The effective ownership is recorded by the lifetime tracker (§5) at the moment the state is created or restored, and that record — not the registration — governs disposal for that tab.

**`ScreenIcon`** — a small closed union, because a live visual is forbidden (ADR 0012):

```csharp
public abstract record ScreenIcon
{
    public static ScreenIcon FromImage(ImageSource source);       // consumer freezes it; catalog never mutates it
    public static ScreenIcon FromResource(object resourceKey);    // preferred: resolved per receiving host, theme-aware
    public static ScreenIcon FromTemplate(DataTemplate template); // fully custom icon content
}
```

Resolution order for resource icons: receiving host's resources, then application resources. A missing resource raises a catalog diagnostic (see §8) and the tab opens with no icon — an icon never fails an open. For `FromImage`, sharing follows a strict three-tier policy, and the library never mutates the consumer's own object: a **frozen** source is shared as-is; an **unfrozen but freezable** source is cloned by the library and the *clone* is frozen and shared; a **non-freezable** source is not assumed shareable across hosts/dispatchers — the catalog raises a diagnostic and omits the icon rather than risk a cross-thread failure.

## 4. Open flow, commit point, and rollback

`OpenScreenAsync(string screenKey, object? parameters = null, CancellationToken cancellationToken = default)`:

1. **Resolve registration.** Unknown key → `KeyNotFoundException` naming the key (programmer error; throws, per ADR 0012).
2. **Compute identity.** `TabKey` from the selector (or `Key` for singletons; or a fresh unique key when no selector exists).
3. **Atomic open through Core — no UI pre-check.** The catalog does **not** check for duplicates itself. A check-then-open sequence in UI would race (two opens could both pass the check, create two states, and one would be wasted) and would duplicate Core logic. Instead the catalog calls the factory-based Core overload (§7 G1) with the computed `TabKey`, the screen's policy override, and a tab factory. Core performs the duplicate decision and the commit as **one operation**:
   - Duplicate + `ActivateExisting` → returns `ActivatedExisting`; **the factory never runs, no state is created** (this is why metadata lives outside the view).
   - Duplicate + `RejectDuplicate` → returns `Rejected`; the factory never runs.
   - No duplicate (or `AllowMultiple`) → Core invokes the factory **exactly once**. The factory runs the registration's `StateFactory(parameters)` and builds the `WorkspaceTab` (title from `TitleSelector`/`Title`, the registration's `ContentKey`, pinned/closable flags, computed `TabKey`). Core validates the produced tab's `TabKey` equals the requested key (Ordinal; mismatch is a programmer error and throws), adds it, and returns `Added`.
   - If the factory throws, Core has added nothing: the catalog returns `Failed` with the exception. If the caller's token is cancelled before this call, the catalog returns `Cancelled` and nothing was created.
   The Core call is the **commit point**. After it, the tab is a normal workspace tab.

   **Atomicity and threading contract.** Core is dispatcher-affine: like the rest of the library, `WorkspaceManager` operations are called on the host's UI thread and are not designed for concurrent cross-thread mutation (the catalog inherits this contract and documents it; it does not add locking around consumer code). Within that model the factory overload guarantees, as one synchronous non-interleaved sequence on the calling thread: the duplicate decision, the factory invocation (only when adding), and the add cannot be interleaved by another open. Factory semantics are exact: on `ActivatedExisting`/`Rejected` the factory is **never invoked**; it is invoked **at most once** per call; if it throws, the workspace is unchanged; if the produced tab's `TabKey` mismatches the requested key, nothing is added and the mismatch throws. The factory runs inside the atomic sequence, so it must be fast and must not reenter the same workspace manager (no nested opens from inside a factory).
4. **Content resolution is the existing pipeline's job.** The host's resolver (the catalog resolver, §2) creates the view on activation, per host, under ADR 0005. A content failure after commit is handled by that pipeline — the existing resolution-failed event and error presentation, with the tab staying open — exactly like a hand-wired resolver today. The catalog does not invent a parallel async transaction over Core's open.

**Unified `Failed` semantics (amends ADR 0012 wording).** `Failed` in the open result covers failures that prevent the tab from being opened **before the commit point** (state factory / tab construction). Content-resolution failure **after** commit is not an open failure and never appears as `Failed`; it belongs to the resolver lifecycle above. ADR 0012's outcome clarification is amended accordingly by an appended amendment (the accepted ADR text is not rewritten).

Result type **[new]**:

```csharp
public enum ScreenOpenStatus { Opened, ActivatedExisting, Rejected, Cancelled, Failed }
public sealed record ScreenOpenResult(
    ScreenOpenStatus Status,
    string ScreenKey,
    string? TabKey,
    WorkspaceTab? Tab,
    string? RejectionReason,
    Exception? Exception);
```

`Rejected` means a policy/guard veto (Core already returns `Rejected` from `OpenTab`); activation of an existing tab is a success status, never a rejection. `Cancelled` is returned only when the caller's token fires **before** the commit point; a cancellation requested after commit produces no `Cancelled` result — the open already succeeded and the caller receives the committed outcome (`Opened`/`ActivatedExisting`).

## 5. Document state ownership (per ADR 0005)

- Document state comes from exactly one of three sources, once per tab: the registration's `StateFactory` at first open, the caller's parameters object itself when no factory is registered (§3), or `RestoreState` for a restored tab (§6). The instance is stored in `WorkspaceTab.State` and is **the same instance** across activations and cross-host transfers; the view factory receives it via `ScreenContentContext.State` in every host.
- Disposal at final close follows the state's **effective ownership** (§3): an explicit registration declaration wins; otherwise factory-created and restored state are library-owned (disposed by the library if `IDisposable`), while state adopted directly from the caller's parameters is consumer-owned and is **never** disposed by the library.
- A view is per-host and disposable by its host under ADR 0005 rules; disposing a view never disposes the document state while the tab lives.
- Mandatory proof (ADR 0012 test list): transfer creates a new view instance over the identical state instance, with no disposal of anything still in use.

**Disposal mechanism.** Ownership without a mechanism is a wish, so the design names one: a UI-layer **state lifetime tracker** (part of the catalog integration, not the catalog registry itself) applies one testable rule — *library-owned state is disposed **exactly once**, when the tab is no longer present in any workspace window and is no longer retained by any recently-closed history owned by that workspace.* The tracker removes its record before disposing, so converging lifecycle events can never dispose twice, and transfers/re-hosting are never treated as end-of-life. Concretely:

| Event | State disposal? |
|---|---|
| Tab transferred between windows (`TabTransferred`) | No — same tab, same state |
| Floating window closes, tabs reattach to primary | No — tabs move, they do not close |
| Tab closed, still in recently-closed history | No — a reopen (Ctrl+Shift+T) must resurrect the tab with its state intact |
| Tab evicted from recently-closed history / history cleared / workspace shutdown | Yes, if library-owned |
| View creation fails in a host | Only resources created for that view are released (host/ADR 0005 rules); the document state survives while the tab lives |
| State declared `ScreenStateOwnership.Consumer` | Never by the library, in all rows above |

**Lifecycle event sources.** The tracker needs more than tab opened/closed: recently-closed eviction (history limit), history clear, tab reopen, and workspace shutdown. The manager's forwarded events cover open/close/transfer today; eviction/clear notifications are **not** assumed to exist — see gap G5 (§7), which adds the minimal hooks rather than letting the tracker guess.

**State ownership ≠ content ownership.** `WorkspaceContentOwnership` governs who releases resolved *content/views* per host (ADR 0005). `ScreenStateOwnership` (registration-level: `Library` | `Consumer`) governs the *document state* over the tab's whole lifetime. The two are independent and both are documented per registration; neither implies the other.

## 6. Restore integration (per ADR 0008)

Restored tabs arrive with `TabKey`/`ContentKey` and `State == null`. The catalog resolver detects a catalog tab with unrestored state and calls the registration's `RestoreState` with the stored `TabKey` before invoking the view factory; the returned object becomes `Tab.State`.

**Restore is single-flight per tab instance.** Content for one tab may be resolved concurrently by several hosts, retried after a cancellation, or re-requested after a failure — none of these may create a second document state. The per-workspace catalog resolver keeps an in-flight restore map keyed by tab ID: concurrent resolves for the same tab share one `RestoreState` invocation; on success the single resulting instance is written to `Tab.State` and the in-flight entry is dropped; on failure the entry is dropped without writing any partial state, so a later retry starts clean. The shared restore is not bound to any single host's cancellation token — one host cancelling its resolve never cancels a restore another host is waiting on. This map is transient coordination inside one workspace's resolver, not a state store, and never lives in the shared catalog.

**Workspace lifetime token.** The token passed to `RestoreState` is neither any host's token nor a caller's: each workspace integration owns a **workspace lifetime cancellation token**, created with the workspace and cancelled only when that workspace is shut down. All hosts of the workspace — primary and floating — share the same restore context and the same single-flight map (floating hosts never get a separate one). Cancelling the workspace token aborts pending restores; no restore may write `Tab.State` after the workspace has ended, and a workspace-cancelled restore disposes nothing that another (still-living) context owns.

Failure taxonomy (ADR 0012, second review): a registration with `IsRestorable = false` is excluded from restore by the consumer's restore flow (the catalog exposes the lookup); a `RestoreState` failure skips that tab with a diagnostic; a document that no longer exists is handled by the consumer's restore-failure policy callback (skip, or an error/recovery placeholder) — never a silent empty tab, and one tab's failure never aborts the remaining tabs.

## 7. Gaps in the current surface and proposed resolutions

| # | Gap | Proposal |
|---|---|---|
| G1 | `OpenTab` has no per-call duplicate policy (the policy is manager-wide, but ADR 0012 requires screen-level policy to win), and a UI-side pre-check would race and could create duplicate document states. | **Additive Core overload** `OpenTab(windowId, tabKey, Func<WorkspaceTab> tabFactory, DuplicateTabPolicy? policyOverride = null, int? index = null, bool activate = true)`: Core resolves the duplicate policy and invokes the factory only when the tab will be added, making decision + commit one atomic operation (§4). `policyOverride = null` means "use `WorkspaceManager.DuplicatePolicy`"; an explicit value overrides for that call only and never mutates the manager's policy. A UI pre-check fallback is **rejected** (duplicated logic, race window). |
| G2 | Default `TabHeader` has no icon slot. | The composed control's default header template gains an icon element fed by a catalog lookup keyed on the tab's `ContentKey` (resource icons bind as dynamic resources, so theme changes re-resolve). A consumer-supplied `ItemTemplate` replaces the default entirely, as today. |
| G3 | No open-result type at UI level. | `ScreenOpenResult`/`ScreenOpenStatus` (§4), deliberately mirroring Core's `WorkspaceTabOpenResult` vocabulary (`Added` → `Opened` at the screen level, where state/factory outcomes exist). |
| G4 | No diagnostics channel for catalog events (missing icon resource, restore skips). | A `ScreenCatalogDiagnostic` event (code, screen key, tab key, message, exception?) on the catalog; hosts may log or surface it. Diagnostics never throw. |
| G5 | The state lifetime tracker (§5) needs recently-closed eviction/clear and workspace-shutdown notifications; the current forwarded event set covers open/close/transfer only. | Minimal additive hooks: a recently-closed-changed notification at the `TabManager`/manager level that **always carries the affected tabs** — for evictions caused by the history limit, for an explicit clear, and for removal on reopen alike — plus a documented shutdown disposal pass in the host integration. The tracker consumes events; it never polls or reconstructs history state itself. |

## 8. Usage examples

Startup registration (application-level catalog, shared by every workspace):

```csharp
var catalog = new ScreenCatalog();

catalog.RegisterScreen<CompanyInfoView>("company-info", screen =>
{
    screen.Title = "بيانات الشركة";
    screen.Icon = ScreenIcon.FromResource("CompanyIcon");
});

catalog.RegisterScreen<InvoiceParameters, InvoiceView>("sales-invoice", screen =>
{
    screen.TitleSelector = p => $"فاتورة مبيعات #{p.InvoiceId}";
    screen.TabKeySelector = p => $"sales-invoice:{p.InvoiceId}";
    screen.StateFactory = p => new InvoiceDocument(p.InvoiceId);
    screen.RestoreState = (ctx, cancellationToken) =>
        ValueTask.FromResult<object?>(new InvoiceDocument(ParseInvoiceId(ctx.TabKey)));
    screen.Icon = ScreenIcon.FromResource("InvoiceIcon");
});

var window = new TabbedWindow { ScreenCatalog = catalog };
```

Opening, from any menu or host:

```csharp
var result = await window.OpenScreenAsync("sales-invoice", new InvoiceParameters(279));
if (result.Status == ScreenOpenStatus.ActivatedExisting) { /* already open — now focused */ }
```

## 9. Out of scope (unchanged from ADR 0012)

No XAML-declared catalog, no routing/navigation framework, no DI container requirement, Core changes limited to exactly two additive items (the G1 factory-based overload and the G5 lifecycle hooks), no changes to the ItemsSource/MVVM path, and no delay to the PR #3 merge: the catalog lands as its own additive step after the current surface is frozen.

**Implementation precondition:** before G1 or G5 is implemented, the then-current source and its existing lifecycle events must be re-checked, so no hook duplicates an event that already exists and no guarantee is assumed that the current structure does not provide. This design was written against the branch at `c0bfd91`; the source check is part of the implementation step, not of this document.

## 10. Decisions from design review (2026-12-09)

1. **G1 approved** in its atomic factory-based form (§7): duplicate decision and commit stay inside Core as one operation; no UI pre-check.
2. **Names kept:** `ScreenCatalog`, `OpenScreenAsync`, `ScreenOpenResult`. No `Workspace*` prefix — the catalog is application-level, and a `Workspace` prefix would wrongly imply ownership by a single workspace.
3. **Default catalog:** `TabbedWindow` creates one when none is supplied; a shared catalog is injected explicitly for multi-workspace applications; floating hosts use their workspace's catalog and never create one (§2).
4. **Second review round (2026-12-09):** state ownership is nullable and inferred by source when undeclared (factory/restore → library, direct parameters → consumer; §3/§5); restores run under a per-workspace lifetime token with a single-flight map shared by all of the workspace's hosts (§6); the singleton `ActivateExisting` catalog default is documented as outranking the workspace manager's policy, with the Core "explicitly-set policy" distinction deliberately deferred (§3).

## 11. Implementation notes (approval conditions, 2026-12-09)

Recorded at design approval; binding on the implementation, not on this document's design:

1. **Recently-closed reopen is not a new open.** Reopening a tab from the recently-closed history keeps the tab's existing `State` and its recorded effective ownership; neither `StateFactory` nor `RestoreState` runs again for that tab.
2. **Disposal failures are diagnostics, never blockers.** If disposing a library-owned state throws, the lifetime tracker raises a `ScreenCatalogDiagnostic` and continues: closing other tabs and disposing other states must not be affected.
3. **Late restore results after workspace shutdown are discarded.** When the workspace lifetime token is cancelled during a restore, the restore's result is never written to `Tab.State`; if the produced state is library-owned and no living context uses it, it is disposed.
4. **Phase 4 implementation note (2026-12-11).** The per-workspace tracker infers ownership from the actual source (factory/restoration → Library; caller parameters → Consumer) unless registration ownership is explicit. It reconciles exact tab instances across all workspace windows and Recently Closed histories; reopens and transfers preserve the existing state/ownership record. It removes the state record before invoking disposal, prefers IAsyncDisposable, and emits non-throwing ScreenCatalog.Diagnostic notifications for disposal failures.

5. **Phase 5 implementation note (2026-12-11).** `TabbedWindow` and the standalone `TabbedWorkspace` control now expose `OpenScreenAsync` and a default catalog; multi-workspace applications inject one shared catalog explicitly. Floating hosts receive the current primary-workspace catalog and reject independent replacement. A weak-key UI registry keyed by `WorkspaceManager` supplies one `CatalogContentResolver` per logical workspace; it owns tab-ID registration bindings, restore single-flight tasks, the workspace lifetime token, and the state tracker. Per-host resolver adapters preserve each host's optional inner resolver while the catalog remains definitions-only.

6. **Restore and commit semantics (2026-12-11).** New opens use `StateFactory` or caller parameters; `RestoreState` is only used for catalog tabs rehydrated with null state. Recently Closed reopen keeps its tab binding and does not re-run either factory. Concurrent hosts share one restore task per tab; a host cancellation only stops that host waiting. Workspace shutdown or permanent tab release discards late results and never writes them to `Tab.State`; library-owned discarded state is disposed unless already known to be shared/consumer-owned/disposed. Post-commit view or restore errors flow through the host content-resolution failure presentation and never change a committed `ScreenOpenResult` to `Failed`.

7. **Header integration (2026-12-11).** The default `TabHeader` resolves icons by `ContentKey`; resource-key icons use dynamic resource references. Consumer `ItemTemplate`/`ItemTemplateSelector` replaces the default header content including its icon slot. Missing/non-shareable resource icons are diagnostics.
