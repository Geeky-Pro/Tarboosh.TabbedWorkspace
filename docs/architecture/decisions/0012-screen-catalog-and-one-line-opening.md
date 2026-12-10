# ADR 0012: Screen Catalog and One-Line Screen Opening

- Status: Accepted

- Date: 2026-12-09

## Context

The library currently offers three consumption levels: the `TabbedWindow` façade, the embeddable `TabbedWorkspace` control with `ItemsSource`/`ItemAdapter`, and full manual composition of `WorkspaceManager` + `FloatingWindowManager`. All three require the consumer to construct tab objects, adapters, header/content templates, and duplicate-screen handling themselves.

Building the trial accounting application proved the gap: the application had to grow its own `WorkspaceService` (`RegisterFactory`, `OpenOrActivate`, `OpenNew`) before opening a screen became practical. Every application-style consumer will re-invent the same service, each with slightly different duplicate, title, and icon behaviour.

The owner's target experience is explicit: an application with N screens (for example 50 `UserControl`s) registers them once, then opens any screen with one call —

```csharp
await Workspace.OpenAsync("company-info");
```

— and the library shows the tab with its registered title, icon, and content, activating the existing tab instead of duplicating it where the screen is a singleton.

A related gap: `WorkspaceTab` deliberately has no `Icon` property, and Core must stay free of WPF types (ADR 0001, ADR 0002), so the icon cannot live on the Core tab as an image. Icon support therefore needs a UI-layer home.

## Decision

### The catalog

1. **Add a Screen Catalog as an official, optional, additive API layer in `Tarboosh.UI`.** Final type/member names are subject to the public API review; the contract in this ADR is binding regardless of naming. Screens are registered once at application startup:

   ```csharp
   Workspace.RegisterScreen("company-info", "Company Information", icon,
       () => new CompanyInfoView());
   ```

2. **A registration carries metadata separately from the view.** The catalog entry holds the screen key, title, icon, duplicate policy, optional pinned/closable defaults, and a content factory delegate. The view is created lazily by the factory, only when a new tab is actually opened. The catalog must answer "is this screen open, and what are its title and icon" **without instantiating the view** — this is what makes duplicate checks and header rendering before content load possible.

3. **Opening delegates to existing Core primitives.** `OpenAsync(screenKey, parameters?)` resolves the catalog entry, computes the tab key — the screen key itself for singleton screens, screen key + parameter identity for documents (for example `sales-invoice:279`) — and delegates to `WorkspaceManager.OpenTab` duplicate policies (`ActivateExisting` by default for singletons; distinct tab keys per document identity). It creates the `WorkspaceTab` with the registered title, renders the registered icon through the built-in header presentation, and resolves content through the existing content-resolution pipeline, with the factory invoked per host under ADR 0005 ownership/caching rules.

4. **The icon lives in the UI layer.** The catalog accepts a WPF icon value and/or an icon key resolved against host resources/theme; the exact representation is settled in the API review. Core types (`WorkspaceTab`, `TabManager`, `WorkspaceManager`) gain **no** icon member and no WPF dependency.

5. **The catalog is a thin layer, not a second engine.** It owns no tab state, keeps no parallel tab collection, and re-implements no lifecycle logic: close guards, recently-closed history, cross-window transfer, and layout persistence all flow through Core unchanged. Persistence continues to store `TabKey`/`ContentKey`; after a restore, tab title/icon metadata is re-resolved from the catalog by key.

6. **Parameters.** `OpenAsync` accepts an optional parameters object, passed to the content factory / view activation. Parameter identity contributes to the document tab key through a consumer-supplied key selector. There is **no implicit string-based identity**: a parameterized screen registered without a key selector opens as a new tab with a fresh unique tab key on every call (`AllowMultiple`), and is never merged with another document by a guessed identity.

7. **Existing levels remain supported and unchanged.** `ItemsSource`/`ItemAdapter` stays the MVVM path, direct Core usage stays the full-control path, and manual composition stays available. The catalog becomes the recommended default for application-style consumers.

### Clarifications from design review (2026-12-09)

The decision above stands as accepted; the following points were settled in design review and are part of the implementation contract:

1. **Typed registrations.** Alongside the untyped registration, the catalog provides generic overloads (for example `RegisterScreen<TParameters, TView>`) so factories and parameters are compile-time checked; the untyped form remains the underlying mechanism.
2. **Icon values must be shareable, never live visuals.** An icon registration accepts a shareable `ImageSource` (frozen where applicable), a resource key resolved against the receiving host's resources (preferred: icons can vary by theme and host), or an icon data template. Registering a live `UIElement`/`Image` instance is not supported — a visual cannot belong to two visual trees, and tabs move between hosts.
3. **Dynamic titles.** A registration may provide a title selector computed from the parameters (for example `Invoice #279`) instead of a fixed title. After opening, the tab title remains updatable through the existing tab rename mechanism when document data changes.
4. **Catalog is application-level; workspaces stay independent (ADR 0011).** The catalog holds screen *definitions* only — never tab state. One catalog may serve multiple independent primary workspaces; an `OpenAsync` call always resolves within the caller's own workspace and its own `WorkspaceManager`.
5. **Restore must reconstruct parameters.** Layout persistence stores `TabKey`/`ContentKey` and never serializes state (ADR 0008), so a document screen's registration must provide a restore path that reconstructs its parameters from the stored tab key (for example a restore selector/parser), building on the existing consumer-rehydration contract. A catalog screen that cannot reconstruct its parameters must declare itself non-restorable, and its tabs are excluded from restore rather than restored empty.
6. **Duplicate-policy precedence.** A screen-level duplicate policy wins; when the screen declares none, the workspace default applies. Singleton screens default to `ActivateExisting`; multi-instance screens rely on their explicit key selector (point 6 of the Decision, as amended). The same policies govern opens initiated from any host in the workspace, not only the primary window.
7. **`OpenAsync` reports an outcome.** It returns a result distinguishing at least: new tab opened, existing tab activated, open rejected (guard/policy), and content creation failed; it accepts a `CancellationToken`. Registration and unknown-key failures throw immediately with messages naming the key (see Enforcement and tests).
8. **Scope guard.** The catalog is a registration/opening convenience over the existing engine — not a navigation framework. Routing, view-model lifecycle frameworks, and region management are out of scope; tab/window/state/close/transfer ownership remains with Core as today. Cross-host transfer keeps ADR 0005 semantics (logical state moves, the destination host creates its own view, document state/ViewModel is neither recreated nor disposed by the move), and catalog + resolver behaviour under transfer must be covered by tests together.

### Second design review clarifications (2026-12-09)

1. **Document identity must be stable, unique, and rebuildable.** The key selector contract requires a key that is stable for the same document, unique within the workspace, derived only from immutable identity (never from mutable data such as a customer name or an editable title), and reconstructible after restore (clarification 5 of the first review). Selector collisions are the consumer's contract violation; the resulting behaviour is whatever the applicable duplicate policy prescribes, and this is documented as such.
2. **Factory scope: views are per-host, document state is per-tab.** The catalog factory creates a *view* bound to the tab's existing logical state; parameters produce that state once, at first open. On cross-host transfer the factory runs again in the destination host and receives the **same** logical state — a transfer never creates new document state and never disposes the state/ViewModel still in use (ADR 0005). A test must prove: transfer creates a new view instance, the document state instance is identical before and after, and nothing still in use is disposed.
3. **Restore failure taxonomy.** (a) Non-restorable screen: excluded from restore by declaration. (b) Restore selector fails (for example malformed key): that tab is skipped with a diagnostic. (c) The document no longer exists: the tab is skipped, or shown in a recovery/error state, according to a consumer policy — never restored as a silent empty tab. One tab's restore failure never aborts the restore of the remaining tabs.
4. **Icon resource resolution.** A resource-key icon is resolved against the receiving host's resources first, then application/shared resources, in that documented order. A missing resource produces a diagnostic and the tab opens without an icon — a missing icon never fails an open. Icons bound through dynamic resources update when the theme changes. The catalog itself holds no reference to any specific `Window` or `FrameworkElement` (it is application-level, clarification 4 of the first review).
5. **Open outcome taxonomy.** Programmer errors throw: duplicate registration and unknown screen keys are exceptions, as established under Enforcement. Operational outcomes are returned, not thrown: `OpenAsync`'s result distinguishes **Opened** (new tab), **ActivatedExisting**, **Rejected** (a guard or policy vetoed the open — distinct from activation, which is a success), **Cancelled** (the caller's token), and **Failed** (content creation or another runtime failure), and carries the tab key, the tab when one exists, a rejection reason, and the exception on failure.

### Enforcement and tests

- Registering the same screen key twice throws immediately with a message naming the key.
- Opening an unregistered key fails fast with a clear exception naming the key; it never opens an untitled or icon-less fallback tab silently.
- Contract tests cover: registration validation, singleton activation without a second factory invocation, document tab keys from parameters, and reading title/icon metadata without creating the view.
- Mandatory cases from design review: duplicate registration rejected with a clear message; singleton opened repeatedly yields one tab; two documents with different identities yield two tabs, the same identity applies the duplicate policy; opening without parameters follows the registration contract; a theme change updates resource-based icons; a missing icon resource key yields a diagnostic and the screen still opens; restore of a deleted document follows the consumer policy (skip or recovery state); restore with one failing tab still restores the others; transfer between hosts creates a new view over the identical document state; transfer during content loading produces no stale results or incorrect disposal; cancelling `OpenAsync` leaves no half-created tab; opening from a floating window applies the same workspace duplicate policies.
- The consumer quick start documents the catalog as the default path and the embedding guide keeps the MVVM path as the advanced alternative.

## Consequences

- One-line screen opening with consistent title, icon, and duplicate behaviour across consumers; the trial application's private `WorkspaceService` pattern graduates into the library, and the application can delete its own copy once it consumes the catalog.
- Icon support becomes official without polluting Core or weakening the Core/UI boundary.
- The addition is additive over the current preview API: it does not block the PR #3 merge or the freeze of the existing surface, but it is new public surface that must pass the same API review, documentation, and test gates before 1.0.
- Registration is code-first only in this decision; a XAML-declared catalog is out of scope unless a consumer scenario appears.
- Two supported ways to open screens now exist (catalog and ItemsSource). Documentation must state clearly which consumer each is for, to avoid the appearance of competing APIs.

## Alternatives considered

1. **Status quo (ItemsSource/adapter only):** rejected because it is proven ceremony-heavy for application consumers — the trial application needed a private WorkspaceService before basic screen opening felt usable, and every consumer would re-invent it differently.

2. **Self-describing screens (title/icon/key declared inside the UserControl or via an interface it implements):** rejected as the primary mechanism because the library must read a screen's key, title, and icon **without creating the view** — for duplicate checks, for showing the header while content loads, and for activating an existing tab. Consumers remain free to organize registration calls next to their screens; the catalog entry is what the library reads.

3. **An `Icon` property on Core `WorkspaceTab`:** rejected because a WPF image type would break Core's framework independence, and a string key in Core would invent a weak, unrenderable contract. The icon is a presentation concern and is solved where rendering happens: the UI-layer catalog.

4. **Catalog in Core:** rejected because content factories create WPF views and icons are WPF concepts; Core keeps the keys and titles it already models, and the catalog composes them from the UI layer.

## Amendment (2026-12-09, API design review)

The outcome clarification in "Clarifications from design review" (point 7) is refined as follows, without changing any other part of this decision: **`Failed` in the open result covers failures that prevent the tab from being opened before the commit point** (document-state factory or tab construction). A content-resolution failure **after** the commit point is not an open failure: the tab remains open and the failure is handled by the existing content-resolver lifecycle (resolution-failed event and error presentation, per ADR 0005). The detailed contract is specified in `docs/development/screen-catalog-public-api-design.md`.

The duplicate-policy clarification (point 6) is likewise made precise: precedence is the registration's policy, then the catalog's screen-level default (for singleton screens, `ActivateExisting`), then the workspace manager's policy. The singleton default therefore outranks the workspace policy unless a registration overrides it; distinguishing a consumer-set workspace policy from the Core default is deferred and would require a Core change. Document-state ownership is inferred from the state's source when a registration does not declare it (factory-created or restored state: library-owned; state adopted directly from the caller's parameters: consumer-owned). Both contracts are specified in the same design document.
