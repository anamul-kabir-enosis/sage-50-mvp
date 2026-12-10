# sdd-tasks

Generate a dependency-ordered, test-first `tasks.md` from the spec and plan.

Pipeline step: `execution.tasks` (short circuit `execution-tasks-scope` with `wsa-feature-unit-test-scope`).

## Inputs
| Input | Required |
| --- | --- |
| `FEATURE_DIR/plan.md` (structure, projects, contracts) | yes |
| `FEATURE_DIR/spec.md` (stories with priorities, scenario ids) | yes |
| `FEATURE_DIR/acceptance-tests.md` (test names and files per scenario) | yes in the pipeline |
| `FEATURE_DIR/test-profile.md`, `test-infra-proposal.md` | when present |
| `data-model.md`, `contracts/`, `research.md`, `quickstart.md` | when present |
| `workflow.json` → `tdd_mode`, `owned_paths`, `ticket_key`, `foundational_test_infra` | yes |
| `.agent/workflow/templates/tasks-template.md`, `verify-matrix.md` | yes |

## Output
`FEATURE_DIR/tasks.md`, indexed.

## Task line format
```text
- [ ] T012 [P] [US1] [test-impact:unit-native] Write failing PostingRulesTests.Post_DemandAboveStock_IsRejected in tests/native/Workshop.Native.Tests/Posting/PostingRulesTests.cpp (US1-AC2)
```
- Checkbox, then `T###` (3 digits, sequential in execution order).
- `[P]` only when the task touches different files and depends on no unfinished task.
- `[USn]` in user-story phases only. Not in Setup, Foundational, or Polish.
- `[test-impact:<tag>]`, one of: `none`, `build-only`, `unit-managed`, `unit-native`, `integration-db`, `ui-automation`, `acceptance-full`. Put a best guess here. `wsa-feature-unit-test-scope` sets the final tag.
- An exact repo-relative file path inside `owned_paths`.
- Test tasks name the test class and method from acceptance-tests.md and the scenario ids in brackets.

## Steps
1. Resolve paths. Return `blocked: run sdd-plan` when plan.md is missing.
2. Copy `templates/tasks-template.md` to `FEATURE_DIR/tasks.md` if it does not exist.
3. Extract: projects and files (plan Project Structure), stories with priorities (spec), records (data-model), boundaries (contracts), setup decisions (research).
4. Write **Phase 1: Setup**: project references, resource-ID reservations, migration file stubs. Only items the plan lists.
5. Write **Phase 2: Foundational**:
   - When `test-infra-proposal.md` exists, copy its tasks here first.
   - When `foundational_test_infra` is true and test-profile.md status is not `ready`, add the test-infra tasks and mark the phase as blocking.
   - Add shared code that more than one story needs.
6. Write **one phase per user story**, in priority order. Each phase states the story goal and its independent test.
7. Order tasks inside a story phase by `tdd_mode`:
   - `wave`: all test tasks of the story (RED), then implementation tasks (GREEN), then optional refactor.
   - `canonical`: pairs of one test task followed by the minimal implementation task that makes it pass. Never put two test tasks before their implementations.
8. Within implementation, order by layer: schema/migration → native data or managed data → posting/core → bridge → UI (MFC dialog, WinForms form) → wiring (menu command, navigation).
9. Write **Phase N: Polish**:
   - `docs/evidence/<TICKET_KEY>/` capture task (test output, logs, debugger checkpoints) `[test-impact:none]`.
   - `docs/traceability/<TICKET_KEY>.md` task: requirement → scenario → test → evidence `[test-impact:none]`.
   - Final verify task at the highest tag of the feature (Debug and Release build).
10. Write **Dependencies & Execution Order**, parallel examples per story, and **Implementation Strategy** (MVP = P1 story).
11. Validate:
    - Every P1 scenario id appears in at least one test task.
    - Every file path is in `owned_paths` (the plan's contract-change entries are not tasks for this ticket).
    - No story phase lacks test tasks.
12. Run `Update-ArtifactIndex.ps1 -Path FEATURE_DIR/tasks.md`.

## Orchestrator mode
- Paths come from the context pack. Derive the available documents by listing `FEATURE_DIR`.
- Chat output is the envelope only.

## Standalone mode
Run `pwsh -File .agent/workflow/scripts/Get-FeaturePrerequisites.ps1 -RequirePlan`, then follow the steps.

## Return envelope
```text
status: pass | blocked
phase_completed: execution.tasks
critical_gaps: [scenarios without test tasks, paths outside owned_paths]
artifacts_touched: [FEATURE_DIR/tasks.md]
task_count: <n>
per_story: US1=<n>, US2=<n>
mvp: US1
next_skill: wsa-feature-unit-test-scope
```

## Next
`wsa-feature-unit-test-scope`, then `execution.refine_tasks` and `execution.analyze`.

## Never
- Never make tests optional. Principle III is non-negotiable.
- Never add a task for a file outside `owned_paths`.
- Never renumber tasks that a previous wave already completed.
