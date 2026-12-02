---
name: dotnet-quality
description: Build, test, review, and maintain quality for the Tarboosh.TabbedWorkspace .NET 10 solution and GitHub Actions workflow.
---

# .NET Quality Skill

Use this skill when changing project files, solution configuration, tests, CI, or when validating a milestone.

## Environment awareness
- The solution targets .NET 10.
- WPF projects target Windows and require a Windows-capable build/run environment.
- Core is `net10.0` and should remain independently testable.
- Do not assume a Linux environment can build/run all WPF projects without the appropriate Windows targeting setup.

## Validation workflow
1. Inspect `global.json`, solution, project files, shared build props, and workflow.
2. Restore dependencies.
3. Build the relevant project(s); build the full solution on Windows.
4. Run the relevant unit tests.
5. Run WPF integration/manual validation on Windows when applicable.
6. Inspect GitHub Actions run status after pushing changes.

## Reporting
- State exact commands executed.
- Distinguish restore, build, unit tests, integration tests, and CI.
- If a command could not run, explain why.
- A workflow YAML file existing does not mean CI passed.
- Test source files existing does not mean tests passed.
- Never invent test counts or success status.

## Code quality
- Keep nullable reference types and analyzers consistent with repository settings.
- Prefer focused tests for behavior and regression risks.
- Avoid unnecessary package additions.
- Keep Windows-specific code isolated in WPF projects.
- Ensure documentation and CI commands match the actual solution/project names.
