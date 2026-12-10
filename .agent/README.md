# .agent — shared Claude Code content

This folder is the single source of truth for the agentic workflow of the Workshop Accounting MVP: rules, skills, commands, reviewer agents and the `wsa-feature` pipeline. It is committed. `.claude/{skills,commands,agents}` are gitignored junctions into it.

## Layout
| Folder | Contents | Read by |
| --- | --- | --- |
| `constitution.md` | Non-negotiable principles and the architecture conformance table (forbidden substitutes). | Every spec/plan/analyze/review phase |
| `rules/` | One convention per file: agent behaviour, branch/commit/PR formats, file ownership, and the native C++, MFC, C++/CLI, COM ADO, C#/WinForms, SQL/Npgsql and test conventions. | `CLAUDE.md` imports them. |
| `skills/` | `SKILL.md` folders. Pipeline wrappers (`sdd-*`, `wsa-feature-*`, `evaluate-and-refine`, `strategic-analysis`, `wsa-feature-run`) and standalone skills (`build-msbuild`, `test-run`, `run-desktop-app`, `quality-review`, `pr-review`, `bdd-*`, …). | `.claude/skills` |
| `commands/` | Slash commands: `/wsa-feature`, `/quality-review`, `/feature-handoff`, `/review-pr`, `/run-tests-and-fix-failures`. | `.claude/commands` |
| `agents/` | Isolated role reviewers: architect, tech lead, spec product, spec QA, success, support. | `.claude/agents`. Dispatched by phase docs. |
| `workflow/` | The pipeline engine: orchestrator doc, phase docs, templates, profiles, PowerShell scripts with Pester tests. See [workflow/README.md](workflow/README.md). | Phase docs and the orchestrator, by relative path |

## One-time setup (per machine and per worktree)
```powershell
pwsh -File .agent/setup-links.ps1
```
The script creates junctions for `.claude/{skills,commands,agents}` that point into `.agent/`.

It is idempotent. `New-FeatureWorktree.ps1` runs it in every new worktree.

Requirements:
- PowerShell 7.2+ and Pester 5+ (for the script tests);
- git;
- GitHub CLI `gh`, authenticated for the repository in `workflow/config.json`;
- for verify phases, VS 2019 v142 toolset with MFC and C++/CLI, .NET Framework 4.8 developer pack, PostgreSQL 18 with `psql` on PATH, and 32-bit psqlODBC. `tools/dev-setup.ps1` (WSA-01/05) installs these.

## Using it
- Run one ticket end to end: `/wsa-feature #<issue>` or `/wsa-feature WSA-nn`. You can add `risk:high`, `tdd:canonical`, or `resume`.
- Run a single phase by hand: `/sdd-specify`, `/sdd-plan`, `/sdd-tasks`, and so on. Each one resolves `FEATURE_DIR` from the current `wsa-nn-*` worktree, or from `WSA_FEATURE_DIR`.
- Tickets can run in parallel: one session per ticket. See [workflow/parallel-features.md](workflow/parallel-features.md).

## Editing
- Edit files here only; the junctions mean there is one copy.
- When you change scripts, run `Invoke-Pester .agent/workflow/scripts/tests`.
- Constitution amendments go through the `sdd-constitution` skill (semver plus a sync-impact report).

## Not committed
These are not committed ([rules/no-commit-workflow-artifacts.md](rules/no-commit-workflow-artifacts.md)):
- `specs/`: per-feature artifacts;
- `.worktrees/`;
- `.claude/`;
- `.scratchpad/`.
