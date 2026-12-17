# sdd-converge

Compare the code in the worktree against spec.md, plan.md, and tasks.md, and append the remaining work as new tasks.

Pipeline step: `implement.converge` (repeatable, at most 3 rounds). Runs after the last open wave of tasks.md and before the final verify.

## Inputs
- `FEATURE_DIR`: spec.md, plan.md, tasks.md (required); acceptance-tests.md.
- `WORKTREE`: the code within the plan's Project Structure and `owned_paths`.
- `.agent/constitution.md`.

## Output
- Only an appended `## Phase N: Convergence` section at the end of tasks.md, when findings exist.
- When converged, tasks.md stays byte-for-byte unchanged.

## Steps
1. Resolve paths. A missing artifact → return `blocked` and name the phase to run.
2. Load:
   - spec: FR-###, buildable SC-###, scenarios `US<n>-AC<m>`, edge cases.
   - plan: decisions, data model, contracts, Project Structure, constitution rows.
   - tasks: ids (find the highest `T###`), phases (find the highest phase number), file paths, completion marks.
   - constitution: MUST statements and the conformance table.
3. Build the intent inventory: one key per FR, SC, and scenario id (`US1-AC2`), plus plan decisions (`plan: posting transaction`) and constitution principles (`Constitution I`).
4. Build the code-scope map from plan and task file paths. Search the worktree per requirement keyword. Keep the assessment inside this scope.
5. Classify each gap:

   | Gap type | Meaning |
   | --- | --- |
   | `missing` | Intent has no implementation or no test |
   | `partial` | Implemented but incomplete, or the test does not assert the scenario outcome |
   | `contradicts` | Code conflicts with the spec, plan, or a constitution MUST |
   | `unrequested` | Code no artifact asked for. Converge never deletes; it appends a review/justify/remove task |

6. Assign severity:
   - CRITICAL: a constitution MUST violation, or `missing`/`contradicts` on a P1 scenario.
   - HIGH: `missing` or `partial` on a core FR or scenario.
   - MEDIUM: `partial` on a secondary item, or `unrequested` with unclear reason.
   - LOW: polish, minor partial, low-risk `unrequested`.
7. Give each finding a stable id `F1..`, a source ref (`FR-003`, `US1-AC2`, `plan: <decision>`, `Constitution II`), evidence (file or area), and the remaining work.
8. Write the findings summary to `FEATURE_DIR/reviews/converge-YYYY-MM-DD.md`:

   ```markdown
   ## Convergence Findings
   | ID | Gap Type | Severity | Source | Evidence | Remaining Work |
   ```
   Add metrics: items checked, findings by gap type and by severity.
9. Findings exist → append to tasks.md:
   ```markdown
   ## Phase N: Convergence
   - [ ] T043 [test-impact:<tag>] <imperative description> per <source-ref> (<gap-type>)
   ```
   - N = highest phase + 1. Ids continue from the highest `T###`.
   - CRITICAL and HIGH first. Constitution findings first, described as `CRITICAL`.
   - Place the new phase below any earlier Convergence phase.
10. No findings → report "Converged: the implementation satisfies the spec, plan, and tasks." Leave tasks.md untouched.
11. Keep a Convergence phase within one worker context: at most about 12 tasks. LOW findings go to the report only, not to tasks.md.
12. When tasks were appended, run `Update-ArtifactIndex.ps1 -Path FEATURE_DIR/tasks.md`.

## Orchestrator mode
- Chat output is the envelope only.
- Appended tasks change `revisions.tasks.md`. The orchestrator does not re-open `start_implement` for convergence tasks; it dispatches `implement.phase` for the new phase.

## Standalone mode
Run `pwsh -File .agent/workflow/scripts/Get-FeaturePrerequisites.ps1 -RequirePlan -RequireTasks`, then follow the steps.

## Return envelope
```text
status: pass
phase_completed: implement.converge
critical_gaps: [CRITICAL/HIGH finding ids]
artifacts_touched: [FEATURE_DIR/tasks.md, FEATURE_DIR/reviews/converge-YYYY-MM-DD.md]
outcome: converged | tasks_appended
appended: <n>
```

## Next
- `tasks_appended` → `implement.phase` for the new phase, then converge again.
- `converged` → `implement.verify` (batch `final`).

## Never
- Never modify spec.md or plan.md.
- Never rewrite, renumber, reorder, or delete existing tasks.
- Never edit code in this phase.
- Never use git history or diffs as the source of intent.
