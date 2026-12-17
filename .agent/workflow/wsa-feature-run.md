# WSA Feature Run

Orchestrator for one GitHub issue (`[WSA-nn]` ticket), from intake to an open PR. Several runs can go in parallel, one per ticket, each in its own worktree ([parallel-features.md](parallel-features.md)).

Read this file only. Open a linked doc when its case comes up.

## Roles
The **parent** (this chat) runs scripts, dispatches workers, asks the operator and posts status lines. It never reads a phase doc, spec.md, plan.md, tasks.md, a review report or a log. Every turn of the parent pays for everything it has read so far, so it keeps only:
- ticket key, `FEATURE_DIR`, `WORKTREE`;
- the last `Complete-Unit` line;
- the gaps to carry into the next gate brief.

Run the parent on Sonnet: the `/wsa-feature` command sets it for its first turn, and the operator keeps the session on it. Judgement sits in the workers and reviewers.

**Workers** are subagents. Top-level units run one after another. A unit is one agent step, or a **short circuit** of steps run by one worker ([pipeline-short-circuits.md](pipeline-short-circuits.md)).

### Dispatch
`Get-ExecutionUnits.ps1 -NextOnly` gives `agent` (the `subagent_type`), `docs` and, for E&R, `evaluate_target`. Never use `general-purpose`. The prompt is this, and nothing more:
```text
orchestrator-mode
Read and follow, in this order: <docs>
Context pack (read it first, do not derive paths again): <FEATURE_DIR>/context-pack.md
Wave: <wave>. Brief: <brief path>                        (implement.phase)
role: <evaluator|refiner>, evaluate_target: <t>, round <N>, verdict: <path>   (E&R)
batch: final                                             (implement.verify)
save                                                     (architect and tech-lead review: write the report)
answers: <operator reply> | apply: <ids> | delta: <base>..HEAD   (second dispatches only)
Return only the envelope the doc defines, with phase_completed: <id>.
```
Give a path, never pasted artifact text. The worker's own rules are in the `wsa-worker` agent.

### After every unit
One call does the gate, decision, revision sync, context pack, history and next phase:
```powershell
pwsh -File .agent/workflow/scripts/Complete-Unit.ps1 -FeatureDir <fd> -Phase <id[,id]> -Skill <agent> [-Gate <key[,key]> -GateStatus <verdict>] [-Decision "<one sentence>"] [-Wave <w> -Commit <sha>] [-UxRunId <id>] [-Status blocked|stopped]
```
It prints `{phase, next, gate, stale_gates, over_limit, wave, brief, fresh_session}`. Go on with `next`; when it is `implement.phase`, use `wave` and `brief` as they are.

- A short circuit passes all its step ids. A wave passes `-Wave` and `-Commit` from the envelope.
- `over_limit` not empty: send the artifact back to its worker once with "shorten to the limit". Still over: ask the operator to split the ticket or accept the size.
- `stale_gates`: see **Reviews**. Do nothing extra at this point.
- `fresh_session: true`: see **Session boundaries**.
- The same wave comes back in `wave` mode although the worker returned `pass`: nothing was ticked. Stop.

Then post the status block (**Chat output**) and dispatch the next unit in the same turn, unless a gate or a stop applies.

## Input
| Field | Required | Source |
| --- | --- | --- |
| Ticket | yes | `#<issue>`, `WSA-nn`, issue URL, or the `wsa-nn-*` branch on resume |
| Risk tier | no | `risk:low\|medium\|high`; otherwise the profile default |
| TDD mode | no | `tdd:wave\|canonical`; otherwise asked on the approval screen |
| Grilling | no | `grill`: one round of decisions before specify, in place of clarify (trial) |
| Extra requirements | no | The rest of the message. Pass it to specify, plan and tasks. |
| Resume | no | `resume` |

## Intake
1. **One approval screen.** Follow [pre-intake.md](pre-intake.md): `Invoke-Intake.ps1 ... -WhatIf`, then one message with the whole plan. One yes covers the configuration, the TDD mode, the risk tier, the `agent:*` labels on the issue and the wave commits in the worktree.
2. **Create.** From the main checkout, run the same command without `-WhatIf`:
   ```powershell
   pwsh -File .agent/workflow/scripts/Invoke-Intake.ps1 -Issue <n|WSA-nn> -TddMode <wave|canonical> [-RiskTier <tier>] [-ShortName "<words>"] [-Grill]
   ```
   Apply toggles the operator asked for with `Set-PipelineSteps.ps1 -Enable ... -Disable ...`, then run `Test-PipelineSteps.ps1`.
3. **Record the approval** when profile, layers, risk tier and steps match the screen. When they differ, show the difference and ask again.
   ```powershell
   pwsh -File .agent/workflow/scripts/Complete-Unit.ps1 -FeatureDir <fd> -Phase intake.materialize,intake.workflow_approve -Gate workflow_approve -GateStatus approve -Decision "<one sentence>"
   ```
   Then `gh issue edit <n> --repo <config.json github_repo> --add-label agent:in-progress`.
4. **`intake.prepare_workspace`**, when enabled: run `Initialize-FeatureGraph.ps1 -FeatureDir <fd>` yourself, then `Complete-Unit.ps1 -Phase intake.prepare_workspace`. It never stops the run ([phases/prepare-workspace.md](phases/prepare-workspace.md) for `skipped` and `update_failed` results).

## Pipeline
`FEATURE_DIR/workflow.json` holds the enabled steps. Steps are toggled, never reordered.
```text
discovery: [grill] → specify + clarify → [triggers] strategic-analysis → E&R(spec) → spec_review ⟂ → customer review ⟂
design:    plan + test-infra-detect → [partial|missing] test_infra_proposal → architect-review ⟂ → E&R(plan)
execution: tasks (with acceptance-tests.md) → E&R(tasks) → analyze (fixes in the same pass)
           → human gates, asked together → implement waves → converge ... until converged → verify (final)
release:   tech-lead-review ⟂ → E&R(code) when there are findings → [ui_surface] ui-automation → customer review ux ⟂
           → human gates and the push question, asked together → open PR
```
⟂ = agent gate.

Per unit type:
1. `kind: script`: run it yourself (intake steps ran inside `Invoke-Intake.ps1`; `release.open_pr` is under **Release**).
2. `gate_batch` or `kind: human_gate`: **Human gates**.
3. An agent step with `gate`: **Reviews**.
4. An agent step with `evaluate_target`: **E&R**.
5. Any other agent step: one dispatch.

Enable `discovery.strategic_analysis` with `Set-PipelineSteps.ps1` only when one of its triggers applies (`phases.json` → `run_when_any`).

### Questions from a worker
Specify and clarify share one round; grill has its own. The worker returns `blocked` and the questions are in `FEATURE_DIR/.scratchpad/<specify|clarify|grill>-questions.md`. Show that file as written, the only artifact text allowed in chat. Wait, then dispatch the same step with `answers: <reply>`. In the `discovery-write` unit, dispatch only `sdd-clarify` for the answers.

### E&R
Cap: `workflow.json` → `evaluate_and_refine.max_iterations` (1, or 2 for high risk).
1. Dispatch `role: evaluator`. `approved`, or only minor items → done.
2. Dispatch `role: refiner` with the verdict path.
3. With a cap of 2, repeat once. Before the second refiner, run `Test-ErProgress.ps1 -Artifact <file> -Iteration 2`; stop when it stalls.
4. After the last refiner the step is finished. There is no second look. An unresolved critical item stops the run; the others go into the next gate brief.

The plan Refiner also gets the architect's report path. For `code`, see **Release**.

### Reviews
Before every agent gate, run `Test-GateDispatch.ps1 -FeatureDir <fd> -Gate <key>`:

| Action | Do |
| --- | --- |
| `skip` | Already passed at this revision. `Complete-Unit.ps1 -Phase <id>` and go on. |
| `dispatch` | Run the review. Record the verdict with `Complete-Unit.ps1 -Gate <key> -GateStatus <verdict>`. |
| `carry` | Passed earlier, the artifact changed since, the passes are used up. No new review. Note it for the next gate brief and go on. |
| `ask` | Not passed and the passes are used up. The operator decides. |

A failed review (`NO-GO`, `rejected`, `not_merge_ready`) with its passes used up: **stop and ask**. Show the blockers (max 5, one line each with the change that settles it) and three choices:
1. **Fix and accept.** A Refiner applies the listed changes. Record `Complete-Unit.ps1 -Phase <id> -Gate <key> -GateStatus GO_WITH_GAPS -Override -Decision "<who accepted what>"` (`approved_with_gaps` for the architect, `merge_ready_with_gaps` for the tech lead).
2. **Fix and review once more.** The same fixes, then one dispatch with `force`.
3. **Stop.**

A stale agent gate is never re-run between steps. Only its own step, or the gate brief, deals with it. A stale **human** gate is asked again with the next gate.

Customer review policy (`workflow.json` → `customer_review_policy`): `none` → record `skipped` without a dispatch; one name → pass `agents: <name> only`.

### Human gates
| Situation | Proceed? |
| --- | --- |
| Gate enabled, mode `mandatory` or `optional` | **No.** One brief, then wait for approve / reject / defer (`skip` only for `optional`). |
| An agent gate passed or E&R approved | **No.** It never replaces a human gate. |
| Gate off or step disabled | Not in the units. Go on. |
| `test_infra_proposal` and test-profile status is `ready` | Record `skipped` and go on. |

**Gates are batched.** A `gate_batch` unit is one message with one brief for all its `gates`; one "approve" answers all of them. Record them in one call with `-Phase` and `-Gate` listing all. When the operator answers one differently, record that one by itself.

The brief fits one screen:
- what was decided, 3–5 lines, from the worker envelopes;
- artifact paths;
- per agent gate: the verdict, and `carry` with one line on what changed since;
- open HIGH gaps with their owner;
- your recommendation.

Record a decision only from the operator's own words. On `reject` or `defer`: `-Status stopped`, label `agent:blocked`, end the turn.

### Session boundaries
When `Complete-Unit` prints `fresh_session: true`, the operator has just answered and the next phase needs nothing from this chat. Say:
```text
Recorded. Continue in a new session to keep the cost down: /wsa-feature WSA-nn resume
(or reply "continue here")
```
End the turn. Everything is on disk. Never add a stop for this: a boundary exists only where the operator already had to answer.

### Test infrastructure
`partial` or `missing` with `foundational_test_infra: true` → stop at `design.test_infra_proposal` with the worker's `proposal_summary`. On approve, a worker writes `test-infra-proposal.md`, and sdd-tasks makes it Phase 2. On reject, stop, or continue with unit-only verification when the operator says so.

With `foundational_test_infra: false` the missing harness belongs to another ticket (WSA-02 build.ps1, WSA-05 TestDb, WSA-07 AppSession). Report it as an open dependency and stop.

### Implement loop
1. Dispatch `implement.phase` with `wave` and `brief`. The worker owns the wave: tests, RED, code, GREEN, ownership check, one commit. Do not verify or commit again.
2. Record it: `Complete-Unit.ps1 -Phase implement.phase -Wave <w> -Commit <sha>`. It returns the next wave, or `implement.converge`.
3. `implement.converge`: `tasks_appended` → `next` is a wave again. `converged` → `implement.verify`. At most 3 converge rounds, then ask.
4. `implement.verify` with `batch: final` runs once: feature filter in Debug, Release build, evidence, traceability, evidence commit.

A wave that returns `fail` or `blocked` after its one retry stays uncommitted. Stop and name the failing tests.

Nothing under `specs/`, `.worktrees/`, `.claude/` or `.scratchpad/` is ever staged. Never push before the operator's yes in **Release**.

### Release
1. `release.tech_lead_review` runs at every risk tier. It is bound to the worktree HEAD.
2. `release.refine_code`, only when the report has a CRITICAL or HIGH finding; otherwise complete the step without a dispatch. The tech-lead report is the verdict, so there is no Evaluator. The Refiner fixes, commits and runs the final verify again.
3. After a Refiner commit, dispatch `release.tech_lead_review` again with `delta: <reviewed sha>..HEAD`. Passing: go on, gaps go into the brief. `not_merge_ready` again: stop and ask, as under **Reviews**.
4. With `ui_surface`: `release.ui_automation`, then `release.customer_review_ux` (pass `-UxRunId`).
5. Prepare the PR before asking: run `Complete-Feature.ps1 -FeatureDir <fd>`, let a worker fill the placeholders of `pr-body.md` ([../rules/pr-description-format.md](../rules/pr-description-format.md)), run it again. The only problems left may be the human gates of step 6.
6. One message: the gates `merge_ready` (and `ux_acceptance`), the PR title and body path, and the question whether to push and open the PR. Pushing is outward-facing and needs its own explicit yes in the answer.
7. Record the gates. On a yes to the push, run `Complete-Feature.ps1 -Push`. It opens the PR and swaps the label to `agent:review`. Then `Complete-Unit.ps1 -Phase release.open_pr -Status completed`.
8. Run `Measure-FeatureRun.ps1 -FeatureDir <fd> [-CompareTo <earlier fd>]` and post its summary line.

**Enforced by script, not by this text.** `Complete-Feature.ps1` and the git `pre-push` hook (`Test-PushAllowed.ps1`) refuse a push when the tech-lead review or the final verify is missing, failed, or older than the code in the push. Only evidence and traceability files may change afterwards. Never use `--no-verify`.

## Resume
1. `Get-FeaturePrerequisites.ps1 -PathsOnly` → `FEATURE_DIR`. Then `Sync-WorkflowRevisions.ps1`, so that edits made while paused mark gates stale.
2. `Get-ExecutionUnits.ps1 -FeatureDir <fd> -From <current_phase> -NextOnly` and go on. `current_phase` is in `workflow-state.json`.
3. For `implement.phase`, get the wave and brief without adding history: `Get-NextWave.ps1 -FeatureDir <fd>`.
4. Missing worktree: `New-FeatureWorktree.ps1 -Branch <branch>`. No `src/graphify-out/graph.json` in it: `Initialize-FeatureGraph.ps1 -FeatureDir <fd>`.

## Chat output
After each unit, only this:
```text
Phase: <id> — <status>
Artifacts: <paths>
Next: <phase or gate> | blocked: <one line>
```
After `workflow_approve` the run is **continuous** until a human gate, a worker that returns `blocked`, or a failed gate. Never ask "shall I continue?" between units.

## Ask before acting
Ask about ambiguous scope, harness gaps, unresolved CRITICAL analyze findings, deviations from the plan, and anything outside `owned_paths` (it needs a `contract-change` issue, which only the operator opens).

One deterministic retry is allowed for a compiler error with file:line, a single failing test, or a lint error on a changed file. The worker does it, not you.

## Stop
| Condition | What unblocks it |
| --- | --- |
| Human gate without a recorded decision | The operator's answer |
| Review failed and its passes are used up | One of the three choices under **Reviews** |
| E&R `blocked`, stalled, or an unresolved critical item | A decision on that item |
| analyze `blocked` on a CRITICAL finding | Yes or no to the proposed change; on yes dispatch again with `apply: <ids>` |
| Verify fails after the retry, or `blocked: ui-lock` | A fix, or the lock's owner finishing |
| `Test-OwnedPaths.ps1` violation | Revert the edit, or a contract-change |
| A script fails | Its stderr |

On every stop: `Complete-Unit.ps1 -Phase <id> -Status blocked` (or `stopped`), label `agent:blocked`, and one line that says what unblocks the run.
