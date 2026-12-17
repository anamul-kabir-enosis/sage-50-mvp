# Evaluate and Refine

One look by a fresh Evaluator, one fix pass by a fresh Refiner. The parent dispatches each role as its own worker. There is no coordinator between them.

| Phase id | Target | Artifact | Who evaluates |
| --- | --- | --- | --- |
| `discovery.refine_spec` | `spec` | spec.md | Evaluator |
| `design.refine_plan` | `plan` | plan.md, plus research.md, data-model.md, contracts/, quickstart.md, test-profile.md | Evaluator. The Refiner also gets the architect's findings. |
| `execution.refine_tasks` | `tasks` | tasks.md, acceptance-tests.md | Evaluator |
| `release.refine_code` | `code` | The diff from the base branch to HEAD in the worktree | The tech lead. `reviews/tech-lead-review-*.md` is the verdict; no Evaluator runs. |

## Cap
`workflow.json` → `evaluate_and_refine.max_iterations` is the number of rounds. The risk tier sets it: 1 for low and medium, 2 for high. One round is one evaluation followed by one refinement. The cap is hard; only the operator extends it.

In the measured runs, round 1 found 143 critical or important items, round 2 found 31 and round 3 found 13.

## Loop (parent)
```text
for N in 1..max_iterations:
  verdict = worker(role: evaluator, N)                        # target code: the tech-lead report
  if verdict is approved, or lists only minor items: exit "approved"
  if verdict is blocked: exit "blocked"
  if max_iterations > 1 and target is not code: run Test-ErProgress.ps1 -Artifact <file> -Iteration N; when stalled: exit "blocked: no-progress"
  result = worker(role: refiner, verdict path, N)
  if result is blocked: exit "blocked"
exit "refined"                                                # no second look; result.unresolved goes on
```
- `refined` with an unresolved `[critical]` item stops the run. Unresolved `[important]` and `[minor]` items go to the next gate brief.
- Target code: after the Refiner committed, the parent dispatches `release.tech_lead_review` again for the delta. That review is the next evaluation.

Each role prompt is: this doc, `role: evaluator | refiner`, `evaluate_target`, N, the context pack path, and for the Refiner the verdict path.

## Role: Evaluator
1. Compose the rubric from [rubrics.md](../rubrics.md): the base section for the target, one extension per entry in `workflow.json` → `layers`, and the ui extension when `ui_surface: true`.
2. Read the artifact. This role may read the target artifact whole. Read the others by section.
3. Score every rubric row `pass`, `partial` or `fail`, each with evidence: a section, an id or a file:line.
4. Set the status:
   - `approved`: every required row passes and no critical item remains;
   - `needs_refinement`: the shape is right, some rows are partial or fail;
   - `rewrite_required`: wrong shape or scope;
   - `blocked`: cannot be judged without a human decision.
5. A constitution MUST violation is `[critical]`. This includes any forbidden substitute from the conformance table.
6. Report every finding in this pass. There is no later pass at the low and medium tiers.
7. Write `FEATURE_DIR/reviews/er-<stem>-<NN>.md` from [templates/er-verdict-template.md](../templates/er-verdict-template.md). `<stem>` is the artifact file name without its extension. `Required changes` lines must match `N. [critical|important|minor] action`.

Never edit the artifact.

## Role: Refiner
1. Read the verdict and the sections it cites.
2. Fix every `[critical]` and `[important]` item. Fix a `[minor]` item only when the fix is one line. In a tech-lead report, CRITICAL and HIGH are critical and important; MEDIUM and LOW are minor.
3. Keep every **Preserve** item. Make the smallest edit. Rewrite only on `rewrite_required`.
4. Stay inside `owned_paths` plus the ticket's evidence and traceability files.
5. An item that needs a decision, contradicts the spec or the constitution, or lies outside `owned_paths` is not fixed. List it under `unresolved` with the reason.
6. Spec, plan and tasks: run `Update-ArtifactIndex.ps1` on each edited artifact. When it prints `OVER LIMIT`, cut the artifact until it fits.
7. Code:
   1. Run the scoped tests with `Invoke-Verify.ps1 -Batch green -Name refine-<N> -Impact <highest tag> -Command '<command from test-profile.md>'`.
   2. Run `Test-OwnedPaths.ps1`. Then commit the files you touched by name: `git -C <WORKTREE> commit -m "<TICKET_KEY> - Refine: <summary>"`. Never commit a failing state: return `blocked` and leave the edits in the tree.
   3. Run `implement.verify` batch `final` ([wsa-feature-implement-verify.md](wsa-feature-implement-verify.md)), because the earlier final verify no longer covers HEAD.
   4. When the commit changed `src/`, run `Update-FeatureGraph.ps1 -FeatureDir <FEATURE_DIR>`. A failed update is a note.
8. Deterministic retry, once: one compiler error with file:line, or one failing test, in the same scope. Then `blocked`.

Never approve your own work.

## Standalone (generic) mode
Without `FEATURE_DIR`, the session runs the two roles as two separate subagents, keeps the verdict in the session and skips `Test-ErProgress.ps1`. The rubric comes from the user, or: C1 correctness, C2 completeness, C3 alignment, C4 quality; for code also build, tests, no new warnings, conventions. When the artifact does not exist yet, a Generator writes the first draft. Skip the loop when the task is trivial.

## Return envelope
Evaluator:
```text
status: approved | needs_refinement | rewrite_required | blocked
phase_completed: <phase id>
critical_gaps: [critical items, one line each]
counts: critical=<n> important=<n> minor=<n>
verdict_path: <path>
```
Refiner:
```text
status: refined | blocked
phase_completed: <phase id>
unresolved: [severity + item + reason]
artifacts_touched: [paths]
commit: <sha> | none      (code)
verify: pass | fail       (code)
```

## Never
- Never let one worker play both roles.
- Never run a round beyond the cap without the operator's yes.
