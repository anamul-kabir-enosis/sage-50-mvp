# WSA Feature Run

Orchestrator for one GitHub issue (`[WSA-nn]` ticket) from intake to an open PR. Several runs can go in parallel, one per ticket, each in its own worktree. See [parallel-features.md](parallel-features.md).

Related docs:
- Catalog: [README.md](README.md)
- Phases: [phases.json](phases.json)
- Steps: [templates/pipeline-steps.json](templates/pipeline-steps.json)
- Gates: [gate-transitions.md](gate-transitions.md)
- Binding: [gate-revision-binding.md](gate-revision-binding.md)
- Human gates: [human-gate-tiers.md](human-gate-tiers.md)
- Reviews: [review-lifecycle.md](review-lifecycle.md)
- Token efficiency: [token-efficiency.md](token-efficiency.md)
- Verify: [verify-matrix.md](verify-matrix.md)
- Rubrics: [rubrics.md](rubrics.md)
- Constitution: [../constitution.md](../constitution.md)

## Roles
The **parent** (this chat) only does these things:
- runs scripts;
- holds human gates;
- builds execution units;
- dispatches Task workers;
- writes state through scripts;
- posts status lines.

It never reads or executes a phase doc inline. That holds even for one-step units and for E&R loops.

The parent keeps only these in memory:
- ticket key and issue number;
- `FEATURE_DIR` and `WORKTREE`;
- `current_phase` and gate statuses;
- critical gaps.

Artifacts, logs and worker transcripts stay on disk.

**Workers** are Task subagents (`run_in_background: true`). Top-level units run in sequence. A unit is one agent step, or one **short circuit** of consecutive agent steps run by a single level-2 worker ([pipeline-short-circuits.md](pipeline-short-circuits.md)).

Every dispatch prompt contains:
1. `orchestrator-mode`.
2. The phase doc path or paths from [phases.json](phases.json) → `phases.<id>.doc`, with the line "Read this file and follow it". Pipeline skills are `disable-model-invocation: true` wrappers, so never tell a worker to invoke a skill.
3. `FEATURE_DIR/context-pack.md` **pasted verbatim**, with the line "Read context-pack.md first; do not re-derive paths. Only Decisions / Key IDs / Artifacts can be stale."
4. The return shape below, with `phase_completed` set to the phase id.
5. Step extras: `evaluate_target` and `max_iterations: 3` for E&R; `customer_review_policy` for customer review; `tdd_mode` and wave/story for implement.
6. Permission to spawn level-3 children where the phase doc says so (E&R evaluator/refiner, product+QA reviewers, success+support reviewers, strategic-analysis lenses).
7. "Work only inside WORKTREE for code; only inside FEATURE_DIR for artifacts; edit only `owned_paths`."

### Return shape (all workers)
```text
status: approved | blocked | GO | GO_WITH_GAPS | NO-GO | pass | fail
phase_completed: <phase id>
critical_gaps: [bullets]
artifacts_touched: [paths]
<extras named by the phase doc>
```

## Input
| Field | Required | Source |
| --- | --- | --- |
| Ticket | yes | `#<issue>`, `WSA-nn`, issue URL, or the `wsa-nn-*` branch on resume |
| Risk tier | no | `risk:low\|medium\|high`; otherwise the profile default |
| TDD mode | asked at pre-intake | `tdd:wave\|canonical` |
| Extra requirements | no | The rest of the message. They are added to specify, plan and tasks. |
| Resume | no | `resume`, or an existing `FEATURE_DIR/workflow-state.json` |

`gh` must be authenticated for the repository in [config.json](config.json). Before intake, check with `gh auth status`. Never print tokens.

## Intake (parent)
1. **Pre-intake** ([pre-intake.md](pre-intake.md)):
   - resolve the issue;
   - show its owned paths and dependency status;
   - ask the TDD mode (every run);
   - confirm the risk tier.
2. **Run intake** from the main checkout:
   ```powershell
   pwsh -File .agent/workflow/scripts/Invoke-Intake.ps1 -Issue <n|WSA-nn> -TddMode <wave|canonical> [-RiskTier <tier>] [-ShortName "<words>"]
   ```
   Intake runs `intake.profile` → `intake.worktree` → `intake.materialize`. It prints JSON with `feature_dir`, `worktree`, `branch`, `profile_id`, `layers`, `enabled_steps` and `open_dependencies`. Record `FEATURE_DIR` and append history:
   ```powershell
   pwsh -File .agent/workflow/scripts/Add-WorkflowHistory.ps1 -FeatureDir <fd> -Phase intake.materialize -SetCurrentPhase intake.workflow_approve -Status in_progress
   ```
   Do not touch the issue yet: labels change only after `workflow_approve` (step 3).
3. **`intake.workflow_approve`** is always a hard stop. Show a one-screen plan:
   - ticket, branch, worktree, profile and layers, risk tier, tdd_mode, ui_surface;
   - owned paths;
   - **open dependencies** (warn: work that needs an unmerged dependency will block at verify);
   - the full `pipeline_steps` list (`id` and `enabled`), the short circuits, and the `workflow.json` path.

   Wait for `approve` / `reject` / `defer` and any toggles. Apply toggles with `Set-PipelineSteps.ps1 -Enable ... -Disable ...`. It re-validates the short circuits. Then:
   ```powershell
   pwsh -File .agent/workflow/scripts/Set-GateStatus.ps1 -FeatureDir <fd> -Gate workflow_approve -Status approve -BoundRevision (git -C <worktree> rev-parse HEAD)
   pwsh -File .agent/workflow/scripts/Add-ContextPackDecision.ps1 -FeatureDir <fd> -Gate workflow_approve -Text "<one sentence>"
   ```
   The plan screen says the run will set the `agent:in-progress` label, so an approve covers it. Then run `gh issue edit <n> --repo <config.github_repo> --add-label agent:in-progress`. Labels are workflow metadata; the approved run covers later label swaps too (`agent:blocked` on a stop, `agent:review` after the PR).
4. **`intake.prepare_workspace`** (when enabled; on by default while `config.json` → `graphify.enabled` is true) is the first unit after the approval. Run it directly, never as a Task ([phases/prepare-workspace.md](phases/prepare-workspace.md)):
   ```powershell
   pwsh -File .agent/workflow/scripts/Initialize-FeatureGraph.ps1 -FeatureDir <fd>
   ```
   It copies `src/graphify-out/` from the main checkout into the worktree, writes `FEATURE_DIR/graphify-scopes.json` and puts the graph path on the context pack's `GRAPH:` line. It never stops the run. When it returns `skipped` because the main checkout has no graph, say once that `Update-FeatureGraph.ps1 -Build` on the main checkout builds it, and continue: workers then use grep.

## Pipeline execution
Source of truth: `FEATURE_DIR/workflow.json` → `pipeline_steps` and `pipeline_short_circuits`.

1. Run `Test-PipelineSteps.ps1 -FeatureDir <fd>`. Abort on errors.
2. Run `Get-ExecutionUnits.ps1 -FeatureDir <fd> -From <current_phase>`. Walk the units in order.
3. `kind: script` steps: `intake.profile`, `intake.worktree` and `intake.materialize` already ran inside `Invoke-Intake.ps1`; on resume, skip them unless `force`. `intake.prepare_workspace` runs as described in **Intake** step 4. `release.open_pr` is handled in **Release** below.
4. `kind: human_gate`: apply **Human gates**. Never fold a gate into the next dispatch.
5. Gate-bound agent steps (`spec_review`, `customer_review_spec`, `architect_review`, `tech_lead_review`, `customer_review_ux`): first run `Test-GateDispatch.ps1 -Gate <key>`. On `skip`, append history with `-GateStatus unchanged` and move on.
6. `kind: agent`: send one Task per unit.
7. Optional steps:
   - `discovery.strategic_analysis` is off by default. Enable it with `Set-PipelineSteps.ps1` when a `phases.json` → `run_when_any` trigger applies.
   - `execution.analyze_fix` stays on while `execution.analyze` is on.
   - `release.ui_automation` and `release.customer_review_ux` follow `ui_surface`.

Steps are never reordered, only toggled.

### After every unit (parent, in this order)
1. Accept or reject the envelope. `blocked`, `NO-GO`, `fail` or `rejected` → apply [gate-transitions.md](gate-transitions.md) and the **Stop** table.
   - **Questions.** sdd-specify and sdd-clarify return `blocked` when they need the operator. Their questions are in `FEATURE_DIR/.scratchpad/specify-questions.md` or `clarify-questions.md`. Show that file's questions as they are written (they are the only artifact text allowed in chat). Wait for the answers, then re-dispatch the same step with `answers: <operator reply>`.
   - **Implement waves.** The sdd-implement worker owns its wave end to end: test tasks, RED verify, implementation, GREEN verify and the wave commit. It returns `wave`, `completed_tasks`, `commit` and `verify`. The parent does not verify or commit the wave again; it records the envelope with `Add-WorkflowHistory.ps1 -Phase implement.phase -Wave <id> -Commit <sha>` (→ `implement.completed_waves`, `implement.commits`).
2. Write gate results only with `Set-GateStatus.ps1`. The script derives `bound_revision`: artifact hashes for the discovery, design and execution gates; the worktree HEAD sha for `tech_lead_review` and `merge_ready`; the spec hash plus `ux_run_id` for `customer_review_ux` and `ux_acceptance` (pass `-UxRunId` from the ui-automation envelope).
3. Run `Sync-WorkflowRevisions.ps1`. It recomputes the artifact hashes, marks dependent gates `stale` and regenerates the context pack. Ticking `[X]` boxes in tasks.md does not count as a change.
4. Run `Add-WorkflowHistory.ps1 -Phase <id> -Skill <skill> [-GateStatus <s>] -SetCurrentPhase <next>`. A short circuit adds one row per step.
5. If step 3 reported `stale_gates`, apply **Stale gates** below before the next unit.
6. Post the status block (see **Chat output**) and dispatch the next unit in the same turn, unless a gate or a stop applies.

### Stale gates
A gate goes `stale` when an artifact it approved changes later, typically after `execution.analyze_fix` edits spec.md or plan.md. The walk stays forward-only:
1. Finish the current unit.
2. Before the next unit, re-run each stale gate once, in pipeline order:
   - an agent gate (`spec_review`, `architect_review`, `customer_review_spec`) is re-dispatched with `delta: <changed artifacts>`, so the reviewer checks only the change;
   - a human gate (`spec_signoff`, `architecture_signoff`, `start_implement`) gets a short re-ask: the changed artifact, a 3–5 line summary of the change, and the same approve / reject / defer choices.
3. Do not re-run the steps between the stale gate and the current position. A NO-GO on the re-run stops the run, as usual.

### Human gates (hard stops)
| Situation | Proceed? |
| --- | --- |
| Gate step enabled and tier mode `mandatory` | **No.** Stop and give a one-screen brief (paths plus recommendation, no artifact bodies). Wait for `approve` / `reject` / `defer`. `skip` is not offered. |
| Gate step enabled and tier mode `optional` | **No.** Same brief. Wait for `approve` / `reject` / `defer` / `skip`. |
| An agent gate passed (spec_review GO, architect approved, E&R approved) | **No.** It never substitutes for the next human gate. |
| Tier mode `off`, or the step is disabled | Set the gate `skipped` with `Set-GateStatus.ps1` and continue. |
| `test_infra_proposal` is `mandatory_when_partial` and test-profile status is `ready` | Skip. |

Record a human decision only from the operator's own words. On every sign-off (`spec_signoff`, `test_infra_proposal`, `architecture_signoff`, `start_implement`, `merge_ready`, `ux_acceptance`), run `Add-ContextPackDecision.ps1` with one sentence. On `reject` or `defer`, set the state status `stopped` (`Add-WorkflowHistory.ps1 -Status stopped`) and the issue label `agent:blocked`, then end the turn.

## Pipeline
```text
discovery: sdd-specify → sdd-clarify → [triggers] strategic-analysis → E&R(spec)
           → sdd-review-specs (gate spec_review) → customer review (policy) → human spec_signoff
design:    sdd-plan → test-infra-detect → [partial|missing] human test_infra_proposal
           → architect-review (gate) → E&R(plan + test-profile) → human architecture_signoff
execution: acceptance-test-design → sdd-tasks → unit-test-scope → E&R(tasks)
           → sdd-analyze → E&R(analyze findings, approved remediation only) → human start_implement
implement: per wave: sdd-implement (RED verify → GREEN verify → commit) ... then sdd-converge; repeat until converged
           → implement-verify (final, Debug+Release, evidence commit)
release:   tech-lead-review (gate) → E&R(code) → human merge_ready
           → [ui_surface] ui-automation → customer review ux (policy) → human ux_acceptance → open PR
```

### Step table
| Phase id | Worker reads |
| --- | --- |
| `intake.prepare_workspace` | parent runs `scripts/Initialize-FeatureGraph.ps1` per `phases/prepare-workspace.md` |
| `discovery.specify` / `clarify` | `phases/sdd-specify.md`, `phases/sdd-clarify.md` |
| `discovery.strategic_analysis` | `phases/strategic-analysis.md` |
| `discovery.refine_spec`, `design.refine_plan`, `execution.refine_tasks`, `execution.analyze_fix`, `release.refine_code` | `phases/evaluate-and-refine.md` with `evaluate_target`, rubric [rubrics.md](rubrics.md) composed by layers |
| `discovery.spec_review` | `phases/sdd-review-specs.md` (spawns the product and QA agents) |
| `discovery.customer_review_spec`, `release.customer_review_ux` | `phases/wsa-feature-review-customer.md` with `customer_review_policy` from workflow.json |
| `design.plan` | `phases/sdd-plan.md` |
| `design.test_infra_detect` | `phases/wsa-feature-test-infra-detect.md` |
| `design.architect_review` | `../agents/architect-review.md` (dispatched as the agent) |
| `execution.acceptance_test_design` | `phases/wsa-feature-acceptance-test-design.md` |
| `execution.tasks` / `unit_test_scope` | `phases/sdd-tasks.md`, `phases/wsa-feature-unit-test-scope.md` |
| `execution.analyze` | `phases/sdd-analyze.md` |
| `implement.phase` / `verify` / `converge` | `phases/sdd-implement.md`, `phases/wsa-feature-implement-verify.md`, `phases/sdd-converge.md` |
| `release.tech_lead_review` | `../agents/tech-lead-review.md` (dispatched as the agent). The agent runs the quality checklist from `../skills/quality-review/SKILL.md` itself; the parent never invokes that skill. |
| `release.ui_automation` | `phases/wsa-feature-ui-automation.md` |

Customer review policy comes from `workflow.json` → `customer_review_policy.{discovery,release}`:
- `both`: both agents.
- `success-review` / `support-review`: that agent only. Pass `agents: <name> only`.
- `none`: set the gate `skipped` and continue.

### Test infra proposal
When test-infra-detect returns `partial` or `missing` and `foundational_test_infra` is true, stop at `design.test_infra_proposal` with the worker's `proposal_summary`. When `foundational_test_infra` is false, do not stop: the missing harness belongs to another ticket (below). A profile with verification `none` (docs) never needs test infrastructure; test-infra-detect returns `ready` for it.
- On approve, a worker writes `FEATURE_DIR/test-infra-proposal.md` from `templates/foundational-test-infra.tasks.md`. sdd-tasks later prepends it as Phase 2.
- On reject, stop. Or, if the operator says so, continue with unit-only verification and record that decision.

A missing dependency harness is not this ticket's work. Examples are WSA-02 build.ps1, WSA-05 TestDb and WSA-07 AppSession. Report it as an open dependency and stop.

### Implement loop (TDD)
Work proceeds in waves:
- `wave` mode: one wave is one user-story phase from tasks.md. Setup and Foundational are waves of their own.
- `canonical` mode: a wave is one test→implementation pair, or up to 3 pairs of the same story.

For each wave:
1. Dispatch `implement.phase` with the wave and `tdd_mode`. The worker ([phases/sdd-implement.md](phases/sdd-implement.md)) runs the whole wave:
   - test tasks, then verify with batch `red` (expect RED), then implementation tasks, then verify with batch `green` (expect GREEN). In canonical mode RED and GREEN alternate per pair. The worker follows [phases/wsa-feature-implement-verify.md](phases/wsa-feature-implement-verify.md) for each run;
   - on GREEN, `Test-OwnedPaths.ps1`, then `git add` of the owned files it changed and one commit `WSA-nn - <wave summary>` ([../rules/commit-message-format.md](../rules/commit-message-format.md));
   - when the commit changed files under `src/`, `Update-FeatureGraph.ps1 -FeatureDir <fd>`, so the next wave queries a current graph. The envelope's `graph` field reports the result; a failed update is a note, never a stop.
   The approved workflow authorizes these commits. Nothing under `specs/`, `.worktrees/`, `.claude/` or `.scratchpad/` is ever staged. **Never push** before `release.open_pr` is approved.
2. Record the envelope (above). Do not dispatch `implement.verify` per wave.
3. After the last wave, dispatch `implement.converge`:
   - `tasks_appended`: loop over the new Convergence phase as more waves.
   - `converged`: continue.

   Cap the loop at 3 converge rounds. After that, stop and ask.
4. Dispatch `implement.verify` once with batch `final`. It runs the feature filter plus a Release build, copies the result files to `docs/evidence/<key>/verify/`, updates `docs/traceability/<key>.md` and commits those two paths (`WSA-nn - Add verification evidence`).

An implement worker that returns `fail` or `blocked` after its one deterministic retry leaves the wave uncommitted: stop the run and report the failing tests.

### Release
1. `release.tech_lead_review`: gate bound to the worktree HEAD sha. Then `release.refine_code` (E&R on the code). The Refiner commits each iteration (`WSA-nn - Refine: <summary>`), so the next Evaluator sees the change, and updates the worktree graph after a commit that touched `src/`.
   - If refine_code committed anything, the tech-lead gate is now bound to an old HEAD. Re-dispatch `release.tech_lead_review` once with `delta: <base sha>..HEAD`. A second `merge_ready_with_gaps` does not loop again: carry the gaps into the merge_ready brief.
2. `release.merge_ready`: human gate, bound to HEAD when approved.
3. When `ui_surface` is set: run `release.ui_automation` (FlaUI under the desktop UI lock). It commits only `docs/evidence/<key>/ui/**` and `docs/traceability/<key>.md`. Then `customer_review_ux` with `-UxRunId`. Then the `ux_acceptance` human gate.
4. `release.open_pr`:
   1. Run `pwsh -File .agent/workflow/scripts/Complete-Feature.ps1 -FeatureDir <fd>` with no `-Push`. It checks:
      - the gates;
      - owned paths and a clean tree;
      - that every commit after the approved HEAD touches only evidence and traceability.
      It writes a draft `pr-body.md` from [templates/pr-body-template.md](templates/pr-body-template.md) when none exists.
   2. A worker fills the draft's placeholders from spec.md, the diff (`git diff <base_commit>..HEAD`) and test-profile.md, following [../rules/pr-description-format.md](../rules/pr-description-format.md). Re-run Complete-Feature; `ready` must be true (no `[...]` placeholders left).
   3. Show the title, the body path and any problems. **Ask the operator** before pushing: pushing and opening a PR is outward-facing.
   4. On a yes, run it again with `-Push`. It keeps `pr-body.md` as written, pushes the branch, opens the PR, and swaps the label to `agent:review` only after `gh pr create` succeeds.
   5. Append history and set the status `completed`.

## Resume
- Read `workflow-state.json`. Run `Sync-WorkflowRevisions.ps1` first so that edits made while paused mark gates stale.
- Continue from `current_phase` with `Get-ExecutionUnits.ps1 -From <current_phase>`. Skip phases already in `history` unless `force`. Re-run `stale` gates.
- If the worktree is missing, re-run `New-FeatureWorktree.ps1 -Branch <branch>`. It re-attaches the existing branch.
- If `intake.prepare_workspace` is enabled and the worktree has no `src/graphify-out/graph.json` (a re-created worktree, or the graph was built after intake), run `Initialize-FeatureGraph.ps1 -FeatureDir <fd> -Update`. Waves already committed are then in the graph.

## Chat output
After each unit, post only this:
```text
Phase: <id> — <status>
Artifacts: <paths>
Next: <phase or gate> | blocked: <one line>
```
Once `workflow_approve` is approved, the run is **continuous**. It proceeds to the next enabled human gate, a stop condition, or a worker that returns blocked, NO-GO or fail. Do not ask "shall I continue?" between agent units.

## Ask before acting
- Ask about ambiguous scope, harness gaps, analyze remediation, implement deviations, and anything outside `owned_paths`. A change outside `owned_paths` needs a `contract-change` issue, and only the operator decides to open it.
- Stop until answered.
- One deterministic retry is allowed for a compiler error with file:line, a single failing test, or a lint error on a changed file.

## Stop
| Condition | Action |
| --- | --- |
| Enabled human gate without a recorded decision | Hard stop |
| `spec_review` / `customer_review_spec` NO-GO | Stop. Loop back to clarify, then re-run the review. |
| `architect_review` rejected | Stop. Fix the plan. |
| E&R `blocked`, `blocked: no-progress`, or `max_iterations` with criticals left | Stop |
| analyze CRITICAL and the operator declines remediation | Stop |
| Verify fails after retry, or `blocked: ui-lock` timeout | Stop the phase |
| `Test-OwnedPaths.ps1` violation | Stop. Revert the stray edit, or the operator files a contract-change. |
| `tech_lead_review` not_merge_ready | Stop |
| Worktree or intake script failure | Stop and report the script's stderr |

On every stop:
- set the label `agent:blocked`;
- set the state status `blocked` or `stopped`;
- give one line that says what unblocks the run.
