# sdd-implement

Execute one user-story wave from `tasks.md` inside the feature worktree, test first, and commit the wave.

Pipeline step: `implement.phase` (repeatable). This worker owns the whole wave: it runs the RED and GREEN verifies itself (following `wsa-feature-implement-verify.md` with batch `red` / `green`) and makes the wave commit. The parent only dispatches `implement.verify` once, with batch `final`, after converge.

## Inputs
| Input | Source |
| --- | --- |
| `WORKTREE`, `FEATURE_DIR`, `TICKET_KEY`, `tdd_mode`, `owned_paths`, `rules` | context pack / `workflow.json` |
| Wave to run (`Phase N` or `USn`) | dispatch prompt |
| tasks.md, plan.md, acceptance-tests.md, test-profile.md | `FEATURE_DIR` (required) |
| data-model.md, contracts/, research.md, quickstart.md | when present |
| Layer rules | `.agent/rules/<rule>.md` for each `workflow.json` → `rules` |
| Verify commands | `.agent/workflow/verify-matrix.md` |

## Outputs
- Code and test changes in `WORKTREE`, committed as one commit per wave.
- tasks.md checkboxes set to `[X]` for completed tasks.

## Steps
1. Resolve paths. Return `blocked: run sdd-tasks` when tasks.md is missing.
2. **Checklist gate** (first wave only). For each file in `FEATURE_DIR/checklists/`, count total, completed, and incomplete items:

   | Checklist | Total | Completed | Incomplete | Status |
   | --- | --- | --- | --- | --- |
   | requirements.md | 16 | 16 | 0 | ✓ PASS |

   Any incomplete item → standalone: show the table and ask "Some checklists are incomplete. Proceed anyway? (yes/no)". Orchestrator: return `blocked: checklists` with the table in `.scratchpad/implement-checklists.md`.
3. Dot-source `FEATURE_DIR/feature-env.ps1`. Work only inside `WORKTREE`.
4. **Ignore files** (first wave only). Check that `.gitignore` covers `bin/`, `obj/`, `Debug/`, `Release/`, `*.user`, `*.suo`, `.vs/`, `*.ipch`, `*.aps`, `*.pdb` outside `dist/`, `TestResults/`. Append missing patterns only when `.gitignore` is in `owned_paths`; otherwise report the gap.
5. Parse the wave's tasks: ids, `[P]`, tags, file paths, dependencies. Before editing code under `src/`, find its callers and callees with the graph on the context pack's `GRAPH:` line (`graphify query` / `path` / `explain --graph <GRAPH>`, see `.agent/rules/graphify.md`), then read only the lines it points to.
6. Execute in `tdd_mode` order:
   - `wave`: write all test tasks of the wave. Run verify for them and expect RED for the new tests only. Then write the implementation tasks. Run verify and expect GREEN.
   - `canonical`: for each test → implementation pair, write the test, verify RED, implement, verify GREEN.
   - Run verify by following `.agent/workflow/phases/wsa-feature-implement-verify.md` with batch `red` or `green` (orchestrator), or the verify-matrix command (standalone).
   - **RED must compile.** C++ and C# tests do not build against an API that does not exist yet. The test task adds the smallest declaration the test needs, inside `owned_paths`: a C++ declaration with a stub body that returns `E_NOTIMPL` or throws, or a C# member that throws `NotImplementedException`. The test then builds and fails at run time with its `RED:` message. A build error is never an accepted RED.
7. Follow the layer rules for every file. Keep edits inside `owned_paths`.
8. Mark each task `[X]` in tasks.md when its verify is green.
9. Same-file tasks run in sequence. `[P]` tasks may run in any order.
10. Before committing, run `pwsh -File .agent/workflow/scripts/Test-OwnedPaths.ps1 -FeatureDir <FEATURE_DIR>`. A violation → `blocked: ownership`.
11. Commit the wave in the worktree. Stage by name only the files this wave changed (they are all inside `owned_paths` after step 10): `git -C <WORKTREE> add -- <file> <file> …`, never `git add -A` or `.`. Then `git -C <WORKTREE> commit -m "<TICKET_KEY> - <wave summary>"` (see `.agent/rules/commit-message-format.md`). `specs/`, `.worktrees/`, `.claude/` and `.scratchpad/` are never staged. Return the new HEAD sha as `commit`.
12. When the commit changed files under `src/` and `GRAPH:` is not `none`, run `pwsh -File .agent/workflow/scripts/Update-FeatureGraph.ps1 -FeatureDir <FEATURE_DIR>`. Report its scope status as `graph`. A failed update is a note in `critical_gaps`, never a `fail`.

## Failures
- One deterministic retry is allowed for: a compiler error with file:line, a single failing test, or a rule violation on a changed file. Fix only what the error cites.
- A second failure → return `blocked` with the error and the command.
- A needed deviation from plan.md (new file, other layer, changed contract) → stop and return `blocked: deviation` with the proposed change. Do not improvise.

## Orchestrator mode
- One wave per dispatch. Do not start the next wave.
- Chat output is the envelope only. Do not paste diffs.
- The orchestrator records the wave in `workflow-state.json` → `implement.completed_waves` and `implement.commits` from the envelope.

## Standalone mode
Run `pwsh -File .agent/workflow/scripts/Get-FeaturePrerequisites.ps1 -RequirePlan -RequireTasks`. Confirm the wave with the user before starting.

## Return envelope
```text
status: pass | fail | blocked
phase_completed: implement.phase
critical_gaps: [failing tests, deviations, ownership violations]
artifacts_touched: [repo-relative paths changed]
wave: <Phase N / USn>
completed_tasks: [T010, T011, …]
commit: <sha> | none
verify: <last verify command> -> pass | fail
graph: updated | skipped | none | update_failed | graphify_not_on_path
```

## Next
Next wave (`sdd-implement` again) until every wave is done; then `sdd-converge`. When converge reports `converged`, the parent dispatches `wsa-feature-implement-verify` with batch `final`.

## Never
- Never write implementation before its failing test.
- Never edit a file outside `owned_paths`.
- Never push, open a PR, or amend another wave's commit.
- Never mark a task `[X]` without a green verify.
