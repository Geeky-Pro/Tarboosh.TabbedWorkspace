# AI Agent Context

This directory is the portable project memory for AI coding assistants. It is committed to Git so that context survives across tools, models, machines, and chat sessions.

## Read order
1. Root `AGENTS.md` — mandatory working rules.
2. `PROJECT_CONTEXT.md` — product purpose, scope, and architecture.
3. `CURRENT_STATE.md` — what is actually implemented and what comes next.
4. `CHANGELOG.md` — chronological changes.
5. `DECISIONS.md` and the linked ADRs — accepted decisions.
6. Relevant `skills/*/SKILL.md` — task-specific engineering guidance.

## Directory map
- `PROJECT_CONTEXT.md`: canonical product and technical context.
- `CURRENT_STATE.md`: verified snapshot; update after meaningful work.
- `CHANGELOG.md`: append-only project progress log.
- `DECISIONS.md`: index of accepted decisions.
- `skills/wpf-workspace-core/SKILL.md`: Core domain and lifecycle guidance.
- `skills/wpf-ui/SKILL.md`: WPF presentation, styling, RTL, and interaction guidance.
- `skills/dotnet-quality/SKILL.md`: .NET build, testing, and quality workflow.

## Maintenance contract
Every implementation task should begin by checking the current state and relevant source files. At the end, update the state and changelog to reflect only verified work. Keep roadmap status, code reality, and test evidence consistent.

This folder supplements—not replaces—the source code, tests, README, specifications, or ADRs. If there is a conflict, accepted ADRs and the current implementation must be examined; do not silently choose whichever document is convenient. Raise and resolve contradictions explicitly.
