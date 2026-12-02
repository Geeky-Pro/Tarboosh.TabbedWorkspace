# Project Changelog

This file records meaningful repository changes and verified progress. Add newest entries at the top. Distinguish implementation from planning and never claim unverified test results.

## 2026-12-03 — Repository foundation and agent context

### Existing foundation (verified by repository inspection)
- Added the .NET solution and project boundaries for Core, WPF UI, Demo, and tests.
- Added the initial `WorkspaceTab` model and `TabManager` operations.
- Added an initial xUnit test suite.
- Added architecture overview, product scope, ADR 0001, roadmap, and Windows CI workflow.
- Updated README with project goals, structure, and build instructions.

### Agent context
- Added root `AGENTS.md` as the universal AI-agent entry point.
- Added this `.agents/` directory with project context, current state, decisions index, and task-specific skills.

### Verification
- Repository files were inspected through GitHub.
- Build, unit-test, and CI success are not verified. Do not interpret the presence of a workflow or test source as a successful run.

## Changelog maintenance
For every future implementation task, add an entry containing:
- Date.
- Summary of files/features changed.
- Important decisions or deviations.
- Tests/build commands actually executed and their outcomes.
- Remaining limitations or follow-up work.
