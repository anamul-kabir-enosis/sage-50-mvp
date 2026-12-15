# Evaluate and Refine

Improve an artifact with a feedback loop:
- A Generator writes the draft. It is skipped when the artifact exists.
- A fresh Evaluator scores it against a rubric.
- A fresh Refiner applies the verdict.

The loop repeats until `approved`, `blocked`, no progress, or the maximum number of iterations.

Phase ids:

| Phase id | Target | Artifact |
| --- | --- | --- |
| `discovery.refine_spec` | `spec` | spec.md |
| `design.refine_plan` | `plan` | plan.md, plus research.md, data-model.md, contracts/, quickstart.md, test-profile.md |
| `execution.refine_tasks` | `tasks` | tasks.md |
| `execution.analyze_fix` | `analyze` | spec/plan/tasks fixes from the approved items of `reviews/analyze-*.md` |
| `release.refine_code` | `code` | The diff from the base branch to HEAD in the worktree |

## Inputs

| Parameter | Default |
| --- | --- |
| Task | Required. In a pipeline: "refine <artifact> against the rubric" |
| Target | `spec`, `plan`, `tasks`, `analyze`, `code`, or `generic` |
| Rubric | [rubrics.md](../rubrics.md): the base section for the target, plus one extension per entry in `workflow.json` → `layers`, plus the ui extension when `ui_surface: true` |
| Max iterations | `workflow.json` → `evaluate_and_refine.max_iterations` (3). Generic mode: 3 unless the user says otherwise. |
| `FEATURE_DIR` | `context-pack.md`. Absent in generic mode. |

When the task or the rubric is missing in generic mode, ask once.

Skip the loop when the task is trivial, the criteria are undefined, or the user wants one draft.

## Loop

```text
output = artifact exists ? artifact : GENERATE(task, rubric)
for N in 1..max:
  verdict = EVALUATE(output, rubric, N)            # writes reviews/er-<stem>-<NN>.md
  if verdict.status in (approved, blocked): break
  progress = Test-ErProgress.ps1 -Artifact <file> -Iteration N
  if progress.stalled: exit "blocked: no-progress"
  if progress.minor_only_exit: exit "approved_with_minor"
  if N == max: exit "max_iterations"
  output = REFINE(output, verdict, N)
deliver(status, N, artifact paths, critical_gaps)
```

Exits: `approved` | `approved_with_minor` | `max_iterations` | `blocked` | `blocked: no-progress`.

## Steps

1. Resolve the artifact path. For `code`, the artifact is the feature diff: before each `Test-ErProgress.ps1` call, write `git -C <WORKTREE> diff origin/<base_branch>...HEAD` to `FEATURE_DIR/.scratchpad/code-diff.patch` and pass that file. The Refiner commits every iteration (below), so the patch changes whenever the code changed.
2. Compose the rubric. Write the composed criteria list to `FEATURE_DIR/.scratchpad/er-<stem>-rubric.md` once.
3. For each iteration N, spawn a **fresh** Evaluator as a Task child (`run_in_background: true`).
   - Give it: the role prompt below, the artifact paths, the rubric file, N, and the verdict path `FEATURE_DIR/reviews/er-<stem>-<NN>.md`.
   - Do not give it the Refiner's reasoning.
4. After the verdict file exists, run:

   ```powershell
   pwsh -File .agent/workflow/scripts/Test-ErProgress.ps1 -FeatureDir <FEATURE_DIR> -Artifact <file> -Iteration <N>
   ```

5. Apply the exit rules from the loop.
   - If iteration 1 is `approved` and has no important or minor items, skip the Refiner.
6. Otherwise spawn a **fresh** Refiner. Give it: the role prompt, the verdict path, the artifact paths, N, and the `owned_paths` list.
7. After the loop, run `Sync-WorkflowRevisions.ps1`. Artifact edits mark dependent gates `stale`, which is expected.
8. Return the envelope. Never return verdict bodies.

## Role prompts

### Generator

- Write the first draft only, in the shape the task asks for.
- Code follows the layer rules in `workflow.json` → `rules`. Keep the scope minimal and inside `owned_paths`.
- Do not self-critique and do not approve.
- When critical information is missing, return blocking questions only.

### Evaluator

- Critique only. Never edit the artifact.
- Score every rubric row as `pass` / `partial` / `fail`, each with evidence: a section, an id, file:line, or command output.
- `approved`: every required row passes and no critical item remains.
- `rewrite_required`: wrong shape or scope.
- `blocked`: cannot judge without a human decision.
- A constitution MUST violation is `[critical]`. This includes any forbidden substitute from the conformance table (for example SQLite, EF, WPF, x64, or a managed-only shell).
- Code target: `fail` C1 and C2 unless the Refiner attached fresh command output for this iteration.
- Write the full verdict to the verdict path, using [templates/er-verdict-template.md](../templates/er-verdict-template.md). `Required changes` lines must match `N. [critical|important|minor] action`.
- Return only: status, iteration, critical_gaps, verdict path.

### Refiner

- Apply the verdict. Never approve.
- Fix every `[critical]` and `[important]` item. Keep every **Preserve** item unless a required change overrides it.
- Make the smallest edit. Rewrite the artifact only on `rewrite_required`.
- Never edit outside `owned_paths` plus the ticket's evidence and traceability files.
- Code target: after the edits, run:
  - `pwsh -File build/build.ps1 -Configuration Debug`.
  - The scoped test command for the highest tag (from [verify-matrix.md](../verify-matrix.md)), under `Invoke-UiLock.ps1` for UI tags.
  - Append the commands and their results under `## Verification (iteration N)` in the verdict file.
  - When verification passes, commit the iteration: `Test-OwnedPaths.ps1` must pass, then `git -C <WORKTREE> add -- <files touched>` and `git -C <WORKTREE> commit -m "<TICKET_KEY> - Refine: <one-line summary>"`. Never leave refine edits uncommitted; never commit a failing iteration (return `blocked` instead, with the edits left in the tree). After a commit that changed files under `src/`, run `Update-FeatureGraph.ps1 -FeatureDir <FEATURE_DIR>` (`.agent/rules/graphify.md`); a failed update is a note, not a block.
- Deterministic retry, once: one compiler error with file:line, or one failing test, in the same scope. Then `blocked`.
- If the verdict contradicts the spec or the constitution, return `blocked`.
- Return only: files touched, verification pass/fail, and the commit sha (code target).

## Orchestrator mode

- The coordinator is the level-2 worker that the parent dispatched, not the parent.
- The children are level 3.
- Chat gets the envelope only.
- On `blocked`, the parent stops and asks the user. Never try an alternative approach without approval.

## Standalone (generic) mode

- Without `FEATURE_DIR`, verdicts stay in the session. Skip `Test-ErProgress.ps1` and rely on max iterations.
- The rubric comes from the user or the generic criteria:
  - C1 correctness, C2 completeness, C3 alignment, C4 quality.
  - For code, also: build passes, tests pass, no new warnings on changed files, conventions.

## Return envelope

```text
status: approved | approved_with_minor | max_iterations | blocked | blocked: no-progress
phase_completed: <phase id>
critical_gaps: [remaining critical/important items]
artifacts_touched: [edited artifacts, FEATURE_DIR/reviews/er-<stem>-NN.md]
iterations: N of max
verdict_path: <last verdict>
```

## Next

Per [gate-transitions.md](../gate-transitions.md):
- `approved` / `approved_with_minor` → next step. Minor gaps go into the context pack with `Add-ContextPackDecision.ps1` (gate key = phase id).
- `max_iterations` with critical items, `blocked`, or `blocked: no-progress` → stop and ask the user.

## Never

- Never let one child play two roles.
- Never run another iteration after `stalled` or `minor_only_exit`.
- Never approve code without fresh build and test evidence.
