# sdd-implement

Run one wave of tasks.md in the feature worktree, test first, and commit it.

Pipeline step: `implement.phase` (repeatable). This worker owns the whole wave: tests, RED, code, GREEN, ownership check, one commit. The parent checks nothing again.

## Inputs
| Input | Source |
| --- | --- |
| Paths, ticket key, owned paths | context pack |
| **Wave brief** | dispatch prompt (`Brief: <path>`). It holds the open tasks, files, acceptance rows, their Gherkin from spec.md, the plan excerpt for those files, and the layer rules that apply. |
| Verify command per tag | `FEATURE_DIR/test-profile.md` § Commands; the row in [verify-matrix.md](../verify-matrix.md) when it is missing there |
| Layer rules | only those the brief names for your files |

Do not read tasks.md, plan.md, acceptance-tests.md or spec.md whole. Open one only for a heading the brief names as cut or left out, and read that line range.

## Outputs
- Code and tests in `WORKTREE`, one commit.
- `[X]` on the finished tasks in tasks.md.

## Steps
1. Read the brief. No brief in the prompt → run `pwsh -File <REPO_ROOT>/.agent/workflow/scripts/Get-NextWave.ps1 -FeatureDir <FEATURE_DIR>`. No tasks.md → return `blocked: run sdd-tasks`.
2. First wave only:
   - A checklist in `FEATURE_DIR/checklists/` with an open item → `blocked: checklists`, with the file and the items (standalone: ask).
   - `.gitignore` must cover `bin/`, `obj/`, `Debug/`, `Release/`, `*.user`, `*.suo`, `.vs/`, `*.ipch`, `*.aps`, `TestResults/`. Append a missing pattern only when `.gitignore` is in `owned_paths`; otherwise report it.
3. Before editing code under `src/`, find callers and callees with the graph on the `GRAPH:` line (`.agent/rules/graphify.md`), then read only the lines it points to.
4. Work in `tdd_mode` order:
   - `wave`: all test tasks → verify `red` → all implementation tasks → verify `green`.
   - `canonical`: per pair: test → `red` → code → `green`.
   - **RED must compile.** The test task adds the smallest declaration the test needs, inside `owned_paths`: a C++ stub that returns `E_NOTIMPL` or throws, or a C# member that throws `NotImplementedException`. The test then fails at run time with its `RED:` message. A build error is never an accepted RED.
5. Verify with one command, as [wsa-feature-implement-verify.md](wsa-feature-implement-verify.md) § Run says:
   ```bash
   pwsh -NoProfile -File <REPO_ROOT>/.agent/workflow/scripts/Invoke-Verify.ps1 -FeatureDir <FEATURE_DIR> -Batch red|green -Name <wave>-red|green -Impact <highest tag> -Command '<command>'
   ```
   `red` passes when the build succeeded and only the new tests fail. Read that from the error lines it prints.
6. Set `[X]` on each task whose verify is green. A task with the tag `none` gets it when its file is written.
7. Run `Test-OwnedPaths.ps1 -FeatureDir <FEATURE_DIR>`. A violation → `blocked: ownership`.
8. Commit. Stage by name only the files of this wave: `git -C <WORKTREE> add -- <file> …`, never `-A` or `.`. Then `git -C <WORKTREE> commit -m "<TICKET_KEY> - <wave summary>"` (`.agent/rules/commit-message-format.md`).
9. When the commit changed `src/` and `GRAPH:` is not `none`, run `Update-FeatureGraph.ps1 -FeatureDir <FEATURE_DIR>`. A failed update is a note, never a `fail`.

## Failures
- One retry for a compiler error with file:line, a single failing test, or a rule violation on a changed file. Fix only what the error cites.
- Failing again → `blocked` with the error and the command. Leave the wave uncommitted.
- A needed deviation from the plan (new file, other layer, changed contract) → `blocked: deviation` with the proposed change. Do not improvise.

## Orchestrator mode
One wave per dispatch. Do not start the next one. Chat output is the envelope only.

## Standalone mode
Run `Get-FeaturePrerequisites.ps1 -RequirePlan -RequireTasks`, then `Get-NextWave.ps1`. Confirm the wave with the user.

## Return envelope
```text
status: pass | fail | blocked
phase_completed: implement.phase
critical_gaps: [failing tests, deviations, ownership violations]
artifacts_touched: [repo-relative paths changed]
wave: <Phase N>
completed_tasks: [T010, T011, …]
commit: <sha> | none
verify: <last verify command> -> pass | fail
graph: updated | skipped | none | update_failed | graphify_not_on_path
```

## Next
The next wave, until every task is ticked; then `sdd-converge`.

## Never
- Never write implementation before its failing test.
- Never edit a file outside `owned_paths`.
- Never push, open a PR, or amend another wave's commit.
- Never mark a task `[X]` without a green verify.
