# Workshop Accounting MVP — agent instructions

The shared conventions live in `.agent/`. Setup is in [.agent/README.md](.agent/README.md); run `pwsh -File .agent/setup-links.ps1` once per clone and worktree. Edit only the files under `.agent/`.

Architecture is fixed by [.agent/constitution.md](.agent/constitution.md) (Principle I). It is an x86 Windows desktop app:
- .NET Framework 4.8 STA launcher and WinForms;
- C++/CLI mixed-mode bridge;
- Win32/MFC shell and dialogs;
- native posting DLL;
- COM session-status service;
- COM ADO over 32-bit psqlODBC, and Npgsql;
- PostgreSQL 18;
- MSBuild v142 (Debug|x86, Release|x86).

Never substitute a technology listed as forbidden in the conformance table.

## Always-on conventions
@.agent/rules/agent-behavior.md
@.agent/rules/file-ownership.md
@.agent/rules/no-commit-workflow-artifacts.md

## Situational conventions
Read the matching file before you touch that area.

| Topic | File | Applies to |
| --- | --- | --- |
| Native C++ | `.agent/rules/native-cpp-conventions.md` | `src/native/**`, `tests/native/**` |
| MFC | `.agent/rules/mfc-conventions.md` | `src/native/Workshop.Shell/**`, `src/native/Workshop.Tasks/**`, `res/**` |
| C++/CLI bridge | `.agent/rules/cppcli-bridge-conventions.md` | `src/bridge/**` |
| COM / ADO | `.agent/rules/com-ado-conventions.md` | native data access, posting, `Workshop.ComServices` |
| C# / WinForms | `.agent/rules/csharp-winforms-conventions.md` | `src/managed/**`, `tests/managed/**` |
| SQL / Npgsql | `.agent/rules/sql-npgsql-conventions.md` | `db/**`, `Workshop.Data` |
| Tests | `.agent/rules/test-conventions.md` | `tests/**` |
| Branch / commit / PR | `.agent/rules/feature-branch-format.md`, `commit-message-format.md`, `pr-description-format.md` | git and GitHub work |
| Skills | `.agent/rules/skill-shape.md` | `.agent/skills/**` |

## Workflow
- To take one ticket to a PR: `/wsa-feature #<issue>`. The orchestrator is [.agent/workflow/wsa-feature-run.md](.agent/workflow/wsa-feature-run.md).
- Phase skills `/sdd-*` replace SpecKit. Tickets can run in parallel, one session per ticket ([.agent/workflow/parallel-features.md](.agent/workflow/parallel-features.md)).
- Build: `pwsh -File build/build.ps1 -Configuration Debug|Release [-Test] [-Integration] [-Filter <expr>]`.
