# Pipeline short circuits

A short circuit runs **consecutive** `kind: agent` steps in **one** level-2 Task worker instead of one worker per step. It saves orchestrator→worker hops. It does not move work into the parent chat, and it does not remove the level-3 children a phase spawns by design.

| Level | Role | Dispatch |
| --- | --- | --- |
| 1 | `wsa-feature-run` parent | Scripts, human gates, one Task per execution unit |
| 2 | Phase-doc worker | Reads one or more `workflow/phases/*.md` in order; E&R coordinator |
| 3+ | Children spawned by a phase | E&R evaluator/refiner; product+QA reviewers; success+support reviewers; strategic-analysis lenses |

Pipeline skills are `disable-model-invocation: true`. The worker prompt names the phase doc files and says "Read this file and follow it". Never tell a worker to invoke or bypass a skill.

## Rules
1. `step_ids` follow pipeline order. A gap between two members is allowed only when every step in the gap is disabled.
2. A circuit has at least two steps, and each step belongs to at most one circuit.
3. `script` and `human_gate` steps are forbidden in a circuit, and they break a circuit.
4. Disabled steps are pruned from circuits automatically (`Set-PipelineSteps.ps1`, `Set-PipelineShortCircuits.ps1`). A circuit left with fewer than two enabled steps dispatches as singles.
5. The `implement.*` steps are not short-circuited; each wave is its own unit.

## Defaults
From `profiles/_shared/default-short-circuits.json`. A profile can override them with its own `pipeline_short_circuits` key, and an empty list disables them.

| id | steps |
| --- | --- |
| `discovery-write` | `discovery.specify` → `discovery.clarify` |
| `design-plan-detect` | `design.plan` → `design.test_infra_detect` |
| `execution-tasks-scope` | `execution.tasks` → `execution.unit_test_scope` |

When `discovery.strategic_analysis` is enabled, it sits right after clarify. Add it to `discovery-write` if you want it in the same worker:
```powershell
pwsh -File .agent/workflow/scripts/Set-PipelineShortCircuits.ps1 -FeatureDir <fd> -Set 'discovery-write:discovery.specify,discovery.clarify,discovery.strategic_analysis'
```
To check without writing: `-ValidateOnly`. To remove all circuits: `-Clear`.

## Dispatch
`Get-ExecutionUnits.ps1` returns two kinds of unit:
- `{type: single, step_id, kind, skill}`: one Task (or the parent, for scripts and gates).
- `{type: short_circuit, id, step_ids}`: one Task whose prompt lists each step's phase doc in order.

The worker returns one envelope. `phase_completed` is the last step, and the envelope adds a `steps_completed: [...]` list. The parent appends one history row per completed step.

If sdd-clarify stops for operator answers inside a circuit, the worker returns `blocked` with the questions. The parent asks the operator, then dispatches the remaining steps of the circuit as a new unit (`Get-ExecutionUnits.ps1 -From discovery.clarify`).
