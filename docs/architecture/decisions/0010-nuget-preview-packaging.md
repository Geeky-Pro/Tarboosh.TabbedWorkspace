# ADR 0010: NuGet Preview Packaging and Release Gates

- Status: Accepted
- Date: 2026-12-04

## Context

The Core engine and WPF UI are separate reusable deliverables. The repository needs repeatable package validation before publishing, while the public API and release policy are still evolving.

## Decision

- Produce two packages: `Tarboosh.TabbedWorkspace` targeting `net10.0`, and `Tarboosh.UI` targeting `net10.0-windows`.
- The WPF UI package declares the Core project/package dependency.
- The current package version is `0.1.0-preview.1`; this is a validation version, not a stable compatibility promise.
- Include repository metadata, package descriptions/tags, XML documentation, and the repository README in both packages.
- Windows CI restores, builds, tests, packs both projects, verifies expected package outputs, and uploads artifacts.
- The workflow does not publish to NuGet.org and requires no NuGet API key.
- Do not add, remove, or select a repository license as part of packaging without an explicit owner decision. A license/release-policy decision remains a release gate.
- Stable release remains blocked on API compatibility review, dependency/package inspection, release signing/tagging, license decision, and owner approval.

## Consequences

- Package creation is reproducible and test-gated.
- Consumers can validate preview artifacts from CI without implying a public NuGet release.
- No credentials or publishing permissions are required for package validation.
- The package split preserves Core independence from WPF.

## Alternatives considered

1. **Publish packages automatically on every push:** rejected while the public API is still evolving.
2. **Combine Core and WPF into one package:** rejected because Core is intended to remain framework-independent.
3. **Choose a license during packaging:** rejected because licensing is an owner-level decision, not an implementation default.
