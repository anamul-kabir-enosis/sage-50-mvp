# WSA Feature — Unit Test Scope

Post-process `tasks.md` after `sdd-tasks`. Steps 1–3 add a `[test-impact:<tag>]` to every task, enforce the TDD order and link test tasks to acceptance-tests.md. Step 4 flags paths outside `owned_paths`.

Phase id: `execution.unit_test_scope`. Usually short-circuited with `execution.tasks` (`execution-tasks-scope`).

## Inputs

| Input | Source |
| --- | --- |
| `FEATURE_DIR` | `context-pack.md` or `Get-FeaturePrerequisites.ps1 -RequireTasks` |
| tasks.md | `FEATURE_DIR/tasks.md` |
| acceptance-tests.md | Test class/method names per scenario |
| test-profile.md | Runnable tiers |
| `tdd_mode`, `owned_paths`, `ticket_key` | `workflow.json` |
| Tag rules | [verify-matrix.md](../verify-matrix.md) § Classification heuristics |

## Outputs

- `tasks.md` edited in place. Checkbox format and the task id sequence are kept; tasks are re-ordered only to fix the TDD order.

## Tags

| Tag | Typical task |
| --- | --- |
| `none` | Docs, `docs/evidence/**`, `docs/traceability/**`, spec artifacts |
| `build-only` | `.vcxproj`, `.csproj`, `Directory.Build.props`, resource IDs with no behaviour |
| `unit-managed` | Test or code under `tests/managed/Workshop.Core.Tests` and the pure managed classes it proves |
| `unit-native` | Native test with trait `Unit`; posting rules, formatting, bridge marshaling |
| `integration-db` | `tests/managed/Workshop.Data.Tests`, native trait `Integration`, `db/**` migrations, data-access classes |
| `ui-automation` | `tests/managed/Workshop.Acceptance/<Area>/`, `.rc` dialogs, WinForms forms, menus |
| `acceptance-full` | `tests/managed/Workshop.Acceptance/E2E/**`, `Txx_*` |

Reclassify by the business outcome a task proves:
- A unit test whose name describes a business story → `integration-db` or `ui-automation`.
- A refactor that a unit test catches → that test's tag.
- An implementation task with no proving test → the highest layer it touches.

## Steps

1. For each task line `- [ ] T### ...`:
   - Add exactly one `[test-impact:<tag>]` after the story label (`[USn]`), or after the id when there is no label.
   - Replace any existing tag that is wrong. Never add a second tag.
2. Link each test task to acceptance-tests.md:
   - Make the description name the file path, the `Class.Method`, and the scenario id(s), for example `(US1-AC2)`.
   - When the table has no row for the scenario, add the row and mark it `planned`.
3. Enforce the TDD order in each `[USn]` phase:

   | `tdd_mode` | Required order |
   | --- | --- |
   | `wave` | All test tasks of the story (RED), then its implementation tasks (GREEN), then an optional refactor task |
   | `canonical` | Pairs: one test task → its minimal implementation task (→ optional refactor), repeated. Never two test tasks before their implementations. |

   When the order is wrong, move lines and renumber only the tasks in that phase. Update every `depends on T###` reference you renumber.
4. Check ownership. Every path in a task description must match `owned_paths`, `docs/evidence/<ticket_key>/**`, or `docs/traceability/<ticket_key>.md`, using the same glob rules as `Test-OwnedPaths.ps1`. List each violation as `critical_gaps: T### <path> outside owned_paths`.
5. When test-profile.md status is not `ready` and `test-infra-proposal.md` exists, confirm that Phase 2 holds the foundational test-infra tasks, tagged from the template.
6. Run `Update-ArtifactIndex.ps1 -Path <FEATURE_DIR>/tasks.md`, then `Sync-WorkflowRevisions.ps1`.

## Orchestrator mode

- Edit `tasks.md` in place. Chat gets the envelope only. Reasoning goes to `.scratchpad/execution.unit_test_scope.md`.
- The tasks evaluator (`execution.refine_tasks`) checks rubric T2, T3 and T5 afterwards. Do not self-approve.

## Standalone mode

Same steps. Print the counts per tag and the violations.

## Return envelope

```text
status: pass | fail
phase_completed: execution.unit_test_scope
critical_gaps: [ownership violations, stories without a test task]
artifacts_touched: [FEATURE_DIR/tasks.md, FEATURE_DIR/acceptance-tests.md]
tasks_updated: N
tags: none=N build-only=N unit-managed=N unit-native=N integration-db=N ui-automation=N acceptance-full=N
```

## Next

`execution.refine_tasks` (evaluate-and-refine, target `tasks`).

## Never

- Never delete a task or change its intent. Only tag, re-order, and link.
- Never invent a tag outside the verify matrix.
