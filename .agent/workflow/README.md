# wsa-feature workflow

A spec-driven, test-first pipeline that takes one GitHub issue (`[WSA-nn] …`) to an open PR. Several issues can be in flight at once. It runs inside Claude Code through `/wsa-feature`. The orchestrator is [wsa-feature-run.md](wsa-feature-run.md).

It is self-contained:
- **No SpecKit.** The `sdd-*` phase docs plus the templates in `templates/` replace `.specify/`.
- **No Python in the engine.** Scripts are PowerShell 7 with Pester tests, and the state files are JSON. The optional `graphify` CLI (code knowledge graph of `src/`) is the only Python tool; the run works without it.

## Map
| File | Purpose |
| --- | --- |
| [wsa-feature-run.md](wsa-feature-run.md) | Orchestrator: intake, dispatch, gates, implement loop, release |
| [pre-intake.md](pre-intake.md) | Dry run and the one approval screen |
| [phases.json](phases.json) | Phase id → phase doc and agent (`default_agent: wsa-worker`), strategic-analysis triggers |
| [templates/pipeline-steps.json](templates/pipeline-steps.json) | Canonical ordered steps (kind, gate, optional, repeatable, evaluate_target) |
| [pipeline-short-circuits.md](pipeline-short-circuits.md) | Merging consecutive agent steps into one worker |
| [human-gate-tiers.md](human-gate-tiers.md), [gate-transitions.md](gate-transitions.md), [gate-revision-binding.md](gate-revision-binding.md), [review-lifecycle.md](review-lifecycle.md) | Gates, verdict transitions, revision binding, review merge rules |
| [rubrics.md](rubrics.md) | Spec/Plan/Tasks/Code rubrics, layer extensions, role rubrics |
| [verify-matrix.md](verify-matrix.md) | `test-impact` tags → MSBuild/NUnit/vstest/FlaUI commands |
| [gherkin-conventions.md](gherkin-conventions.md) | Scenario ids `US<n>-AC<m>` and writing rules |
| [token-efficiency.md](token-efficiency.md) | Where the cost is, chat vs artifacts, progressive reads, retries |
| [parallel-features.md](parallel-features.md) | Worktrees, owned paths, per-feature PostgreSQL databases, desktop UI lock |
| `phases/` | Phase docs that workers read: `sdd-*`, `wsa-feature-*`, `evaluate-and-refine`, `strategic-analysis`, `prepare-workspace` |
| `../hooks/` | `pre-push`: refuses a feature-branch push without tech-lead review and final verify. Installed by `setup-links.ps1`. |
| `templates/` | Artifact templates and JSON seeds |
| `profiles/` | Stack profiles by path area, plus `_shared/risk-tiers.json` (human gates, gate batches, E&R cap, review passes) and `default-short-circuits.json` |
| `scripts/` | Deterministic state engine (`WorkflowLib.psm1`) and CLI wrappers; `tests/` holds the Pester suite |
| [config.json](config.json) | Repository, base branch, folder roots, database naming, UI lock, graphify scopes, labels, artifact size limits, session boundaries |

## Pipeline
```text
intake      dry run → [human] one approval screen → profile, worktree, materialize → prepare_workspace (graph of src/ copied into the worktree and updated)
discovery   (grill) → specify + clarify → (strategic-analysis) → E&R spec → spec review ⟂ → customer review ⟂ → [human] spec_signoff*
design      plan + test-infra-detect → [human] test_infra_proposal → architect-review ⟂ → E&R plan → [human] architecture_signoff*
execution   tasks + acceptance-tests → E&R tasks → analyze (fixes in the same pass) → [human] start_implement*
implement   one worker per wave (tests, RED, code, GREEN, commit) → converge … until converged → final verify (Debug, Release, evidence)
release     tech-lead-review ⟂ → E&R code → (ui-automation → customer review ux ⟂) → [human] merge_ready*, ux_acceptance* and the push → open PR
```
`*` = asked together with other gates, depending on the risk tier ([human-gate-tiers.md](human-gate-tiers.md) § Batches).

⟂ = agent gate, bound to an artifact revision. `[human]` = hard stop, unless the risk tier turns it off.

## FEATURE_DIR
Each feature has a folder at `Sources/specs/wsa-nn-<slug>/` in the main checkout. It is gitignored and created by `Initialize-FeatureArtifacts.ps1`.
```text
workflow.json            ticket, profile, layers, owned_paths, env, pipeline_steps, short circuits (config; toggled by scripts)
workflow-state.json      current_phase, status, revisions, gates, test_session, implement, history (written by scripts only)
context-pack.md          generated; every worker gets its path
decisions.md             answers of the grilling round, when it ran
feature-env.ps1          WSA_FEATURE_DIR, WSA_CATALOG_DB, WSA_TEST_DB_PREFIX
graphify-scopes.json     worktree graph path and seed status (intake.prepare_workspace; GRAPH: line of the context pack)
spec.md plan.md research.md data-model.md quickstart.md contracts/ tasks.md
test-profile.md test-infra-proposal.md acceptance-tests.md checklists/ reviews/ pr-body.md
.scratchpad/             worker reasoning, verify logs, wave briefs (never committed)
```
Code lives in the worktree `Sources/.worktrees/wsa-nn-<slug>/`. Evidence and traceability for the ticket are committed in the worktree under `docs/evidence/WSA-nn/` and `docs/traceability/WSA-nn.md`.

## Scripts
Each script is run as `pwsh -File .agent/workflow/scripts/<name>.ps1`. Each prints JSON. The parent never hand-edits `workflow.json` or `workflow-state.json`.

| Script | Use |
| --- | --- |
| `Invoke-Intake.ps1 -Issue <n\|WSA-nn> -TddMode <wave\|canonical> [-RiskTier] [-ShortName] [-BaseBranch] [-Grill] [-WhatIf]` | Full intake; `-WhatIf` prints the approval screen |
| `Resolve-Profile.ps1 (-Issue n \| -OwnedPaths …) [-RiskTier]` | Profile, layers, gates (no writes) |
| `New-FeatureWorktree.ps1 -Branch wsa-nn-slug [-BaseBranch]` | Create or reuse the worktree and run setup-links |
| `Initialize-FeatureArtifacts.ps1 …` | Write FEATURE_DIR (called by intake) |
| `Set-PipelineSteps.ps1 -Enable a,b -Disable c`, `Set-PipelineShortCircuits.ps1 -Set id:a,b;id2:c,d` (upsert) / `-Remove id` / `-Clear` / `-ValidateOnly`, `Test-PipelineSteps.ps1` | Step toggles and validation |
| `Get-ExecutionUnits.ps1 [-From <phase>] [-NextOnly]` | Ordered dispatch units with agent and docs |
| `Complete-Unit.ps1 -Phase a,b [-Gate g,h -GateStatus s] [-Decision] [-Override] [-Wave -Commit] [-Status]` | The parent's one call after a unit: gates, decision, revisions, context pack, history, next phase, next wave brief |
| `Get-NextWave.ps1`, `New-WaveBrief.ps1 -Wave` | The next open wave and its brief |
| `Invoke-Verify.ps1 -Batch red\|green\|final -Impact <tag> -Command '…'`, `Get-VerifyDigest.ps1 -Log` | Run a build or test, keep the log on disk, print PASS or FAIL and the error lines |
| `Set-GateStatus.ps1 -Gate -Status [-BoundRevision] [-UxRunId] [-Override]`, `Test-GateDispatch.ps1 -Gate` | Gates (standalone use), and skip / dispatch / carry / ask before a review |
| `Sync-WorkflowRevisions.ps1`, `Sync-ContextPack.ps1`, `Add-ContextPackDecision.ps1 -Gate -Text`, `Add-WorkflowHistory.ps1 -Phase …` | State upkeep (standalone use and resume) |
| `Update-ArtifactIndex.ps1 -Path`, `Test-ErProgress.ps1 -Artifact -Iteration` | Artifact index and size limit, E&R convergence |
| `Get-FeaturePrerequisites.ps1 [-PathsOnly] [-RequirePlan] [-RequireTasks]` | Path resolution for standalone `sdd-*` runs |
| `Test-OwnedPaths.ps1` | Ownership check before every commit and at tech-lead review |
| `Invoke-UiLock.ps1 -Owner WSA-nn -Command '…'` / `-Status` | Machine-wide desktop UI lock |
| `Initialize-FeatureGraph.ps1 [-NoUpdate] [-Force] [-WhatIf]` | `intake.prepare_workspace`: copy `src/graphify-out` from the main checkout into the worktree, update it to the worktree's code, write `graphify-scopes.json` |
| `Update-FeatureGraph.ps1 [-FeatureDir] [-RepoRoot] [-Build]` | `graphify update` after a commit that changed `src/` (worktree), or build/refresh the main graph (`-Build`) |
| `Complete-Feature.ps1 [-Push] [-Draft]` | Release checks, PR body, push and PR (push only after approval) |
| `Test-PushAllowed.ps1` | Called by the `pre-push` hook |
| `Measure-FeatureRun.ps1 [-CompareTo <fd>]` | Tokens, agents, rework and graph use of a run → `reviews/run-metrics.json` |
| `Remove-MergedWorktrees.ps1 [-Remove] [-DeleteBranch]` | Report merged worktrees; remove them after a yes |
| `Remove-FeatureWorktree.ps1 -Branch … [-DeleteBranch] [-DropDatabases]` | Remove one worktree |

`FeatureDir` defaults to `WSA_FEATURE_DIR`, or to the current `wsa-nn-*` worktree's feature folder.

Tests: `Invoke-Pester .agent/workflow/scripts/tests`.

## Differences from the matrix-feature workflow this was ported from
| matrix-feature | wsa-feature |
| --- | --- |
| SpecKit `.specify/` scripts, templates, hooks | `sdd-*` phase docs, `templates/`, `Get-FeaturePrerequisites.ps1` |
| Python + YAML | PowerShell 7 + JSON + Pester |
| AzDO stories `en-<id>`, `AB#` commits | GitHub issues `[WSA-nn]`, branch `wsa-nn-slug`, commits `WSA-nn - …`, PR `Closes #n` |
| Nested repos, sparse checkout, per-project graphify graphs with an optional merge | One repository, one worktree per ticket, `owned_paths` enforcement, one graphify graph of `src/` |
| Cake + dotnet test + integration slots | `build/build.ps1` (MSBuild x86) + NUnit/vstest + per-feature PostgreSQL databases |
| Playwright UX path | FlaUI `release.ui_automation` under a desktop UI lock, triggered by `ui_surface` |
| `prepare_workspace` (seed graphify-out into worktrees) | `intake.prepare_workspace`: same role for the `src/` graph; no merge step, no pre-intake question |
| Low-tier `false` gates still enabled (bug) | `off` and `false` both disable the gate step |
