# Release Policy

## Versioning

Tarboosh.TabbedWorkspace follows [Semantic Versioning](https://semver.org/):

- **MAJOR** — breaking public API or behavior changes.
- **MINOR** — new features that are backward compatible.
- **PATCH** — backward-compatible bug fixes.
- **Pre-release** (`-preview.N`) — public previews before a stable line.
  During the 0.x phase, breaking changes may land in minor releases and
  are always called out in [CHANGELOG.md](../CHANGELOG.md).

Both packages (`Tarboosh.TabbedWorkspace` and `Tarboosh.UI`) share one
version number and are released together. `Tarboosh.UI` always depends on
the matching Core version.

## Release process

1. Update `CHANGELOG.md`: move Unreleased notes under the new version with
   the release date.
2. Bump `<Version>` in both library projects and the package consumer
   sample to the same value.
3. Merge to `main` with green CI (build, tests, package validation).
4. Tag the release commit as `v<version>` (for example
   `v0.2.0-preview.1`) and push the tag.
5. The publish workflow (planned — not yet checked in; see the PR notes) will verify the tag matches the project version,
   builds, tests, packs both projects, and publishes to NuGet.org using
   Trusted Publishing (OIDC) — no long-lived API key is stored.
6. Verify a clean install from NuGet.org in the package consumer sample
   before announcing the release.

Published NuGet versions are immutable: a version number is never reused.
A defective release is unlisted and superseded by a fixed version.

## Support window

- The current stable minor line receives bug fixes.
- Preview lines receive fixes only in the next preview; there is no
  backporting to older previews.
- Commercial licensees may agree extended support in their contract.

## Compatibility promises (from 1.0)

- Public API removals or signature changes require a major release.
- Theme resource keys (`Workspace.*`) are part of the public contract;
  renaming or removing one is a breaking change.
- Layout persistence files remain readable within a major version, or a
  migration is provided.
