# AI Agent Instructions

This file is the entry point for every AI coding assistant working in this repository.

## First steps
1. Read this file completely.
2. Read `.agents/README.md` and `.agents/PROJECT_CONTEXT.md`.
3. Read `.agents/CURRENT_STATE.md` before proposing or implementing work.
4. Read the relevant skill in `.agents/skills/` before making architectural, WPF, or test changes.
5. Read the relevant architecture documents under `docs/`; ADRs are authoritative for accepted decisions.

## Project identity
Tarboosh.TabbedWorkspace is an independent, reusable, browser-style tabbed workspace engine for WPF applications, built with C# and .NET 10. The repository is public at https://github.com/Geeky-Pro/Tarboosh.TabbedWorkspace.

## Non-negotiable product decisions
- Horizontal browser-style tabs only. Vertical tabs are out of scope.
- Build a custom implementation; do not make a commercial tab/docking suite the engine foundation.
- Keep the Core independent of WPF visual objects.
- Never transfer/reparent a live WPF visual between windows. Transfer logical tab identity and state; let the destination host create its own view.
- Floating windows, tear-off, re-attach, and cross-window tab merging are in scope, but only after core lifecycle stability.
- No IDE-style docking panels or split-pane/tiling workspace engine.
- Light/Dark themes, RTL, accessibility, DPI, and multi-monitor behavior are explicit requirements.
- Persist workspace layout metadata only; do not persist business-document contents.
- Do not add a license file until the project owner explicitly chooses a license.

## Engineering rules
- Inspect the existing implementation before editing; do not assume the repository is empty or match a design from memory.
- Preserve public API compatibility where practical. If a breaking API change is justified, explain it and add/update tests.
- Keep business/application-specific behavior out of this reusable library.
- Prefer small, cohesive changes with unit tests.
- Do not claim build, test, or CI success unless the command or workflow result was actually observed.
- Do not mark planned work complete merely because documentation describes it.
- Update `.agents/CURRENT_STATE.md`, `.agents/CHANGELOG.md`, and relevant docs when implementation status or decisions change.
- Record new durable architectural decisions as numbered ADRs under `docs/architecture/decisions/`.
- Avoid adding dependencies without a clear need and documented rationale.
- Keep code identifiers and source comments in English. User-facing explanations may be Arabic or English.

## Definition of done
- Implementation matches the accepted scope and architecture.
- Relevant tests are added or updated.
- Build and tests are run where the environment supports them; limitations are reported honestly.
- Documentation and agent context are updated.
- No unrelated files or generated artifacts are included.

## Where to find context
- `.agents/PROJECT_CONTEXT.md`: goals, scope, architecture, accepted decisions.
- `.agents/CURRENT_STATE.md`: verified implementation status and next action.
- `.agents/CHANGELOG.md`: chronological project progress.
- `.agents/DECISIONS.md`: decision index and rules for recording decisions.
- `.agents/skills/`: focused agent playbooks.
- `docs/architecture/`, `docs/specifications/`, `docs/development/`: detailed project documentation.

When in doubt, preserve accepted decisions and ask the project owner before changing product scope.
