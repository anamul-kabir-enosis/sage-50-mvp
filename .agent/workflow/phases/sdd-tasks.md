# sdd-tasks

Map every acceptance scenario to a named test (`acceptance-tests.md`), then write the dependency-ordered, test-first `tasks.md`. One worker, one pass.

Pipeline step: `execution.tasks`. It includes the former acceptance-test-design and unit-test-scope steps.

## Inputs
| Input | Required |
| --- | --- |
| `FEATURE_DIR/spec.md`: stories, priorities, Gherkin scenarios, edge cases, MVP ids | yes |
| `FEATURE_DIR/plan.md`: Project Structure, Verification, contracts | yes |
| `FEATURE_DIR/test-profile.md`: runnable tiers and status; `test-infra-proposal.md` when present | yes |
| `data-model.md`, `contracts/`, `research.md`, `quickstart.md` | when present |
| `workflow.json` → `tdd_mode`, `owned_paths`, `ticket_key`, `foundational_test_infra` | yes |
| `templates/acceptance-tests-template.md`, `templates/tasks-template.md`, [verify-matrix.md](../verify-matrix.md), [gherkin-conventions.md](../gherkin-conventions.md), `.agent/rules/test-conventions.md` | yes |

## Outputs
`FEATURE_DIR/acceptance-tests.md` and `FEATURE_DIR/tasks.md`, both indexed.

## Part 1: acceptance-tests.md
1. Return `blocked: run sdd-plan` when plan.md is missing.
2. List every P1 scenario. Add the P2 scenarios that reuse a P1 fixture with no new harness. A requirement with no scenario gets a row with its requirement id (`FR-012`). Never create a scenario id here: report the missing scenario as a gap for the spec.
3. List under `## Not automated`, with the reason, every other scenario of the spec (P2 and P3 included) and every statement with no observable outcome.
4. Choose the lowest tier that observes the outcome:

   | Outcome observed in | Project | Shape |
   | --- | --- | --- |
   | Pure managed logic (Money, validators, mappers) | `tests/managed/Workshop.Core.Tests/<ProdFolder>/` | NUnit `[Test, Category("Unit"), Description("US1-AC1")]` in `<Class>Tests` |
   | Database state through Npgsql or migrations | `tests/managed/Workshop.Data.Tests/<ProdFolder>/` | NUnit `[Test, Category("Integration"), Description("US1-AC1")]`, WSA-05 `TestDb` fixture |
   | Native logic (posting rules, formatting, bridge marshaling) | `tests/native/Workshop.Native.Tests/<ProdFolder>/` | `TEST_CLASS(<Class>Tests)` + `TEST_METHOD(...)` with `TEST_METHOD_ATTRIBUTE(L"Scenario", L"US1-AC1")` and trait `L"Unit"` or `L"Integration"` |
   | Window, dialog, menu, status bar | `tests/managed/Workshop.Acceptance/<Area>/` | NUnit `[Test, Category("UI"), Description("US1-AC1")]`, WSA-07 `AppSession` + page objects; MFC controls by resource ID, WinForms by `Name` |
   | Full MVP acceptance test (T01–T10) | `tests/managed/Workshop.Acceptance/Txx_<Name>/` (WSA-19 owns `E2E/`) | `T<nn>_<Short_Name>` class |

5. Name the test. Unit: `Method_State_Expected`. Integration and UI: `Subject_Condition_Outcome`. The scenario id stays in the attribute, never in the name or a comment.
6. Write the table from the template, in spec order. Do not copy the Gherkin: the wave brief takes it from spec.md. The status is `planned`. Write no test stubs: the implement wave writes the tests.

## Part 2: tasks.md
Task line:
```text
- [ ] T012 [P] [US1] [test-impact:unit-native] Write failing PostingRulesTests.Post_DemandAboveStock_IsRejected (US1-AC2) — `tests/native/Workshop.Native.Tests/Posting/PostingRulesTests.cpp`
```
- `T###`: 3 digits, sequential in execution order.
- `[P]`: only when the task touches different files and depends on no unfinished task.
- `[USn]`: in user-story phases only.
- `[test-impact:<tag>]`: exactly one, and final. No later step corrects it.
- One exact repo-relative path inside `owned_paths`.
- A test task names the class and method from acceptance-tests.md and its scenario ids, each id written out (no `AC1..AC4`).

Steps:
1. Copy the template when tasks.md does not exist.
2. Write **Phase 1: Setup**: only the project references, resource-ID reservations and migration stubs that the plan lists.
3. Write **Phase 2: Foundational**: the tasks of test-infra-proposal.md first, when it exists. Then shared code that more than one story needs. When `foundational_test_infra` is true and the test-profile status is not `ready`, add the test-infra tasks and mark the phase as blocking.
4. Write one phase per user story, in priority order, with its goal and independent test. Order the tasks by `tdd_mode`:

   | `tdd_mode` | Order |
   | --- | --- |
   | `wave` | All test tasks of the story (RED), then its implementation tasks (GREEN), then an optional refactor task |
   | `canonical` | Pairs: one test task, then its minimal implementation task. Never two test tasks before their implementations. |

   Within implementation: schema/migration → native or managed data → posting/core → bridge → UI → wiring.
5. **Size each phase for one worker context.** A phase has at most about 12 tasks and 15 files. Split a larger story into `Phase N: User Story <n> part a` and `part b`. Each part has its own tests and can be committed alone.
6. Tag each task by the outcome that proves it:

   | Tag | Typical task |
   | --- | --- |
   | `none` | Docs, `docs/evidence/**`, `docs/traceability/**` |
   | `build-only` | `.vcxproj`, `.csproj`, props, resource IDs with no behaviour |
   | `unit-managed` | Core.Tests and the pure managed classes they prove |
   | `unit-native` | Native trait `Unit`: posting rules, formatting, bridge marshaling |
   | `integration-db` | Data.Tests, native trait `Integration`, `db/**` migrations, data-access classes |
   | `ui-automation` | `Workshop.Acceptance/<Area>/`, `.rc` dialogs, WinForms forms, menus |
   | `acceptance-full` | `Workshop.Acceptance/E2E/**`, `Txx_*` |

   An implementation task takes the tag of the test that proves it. With no such test, it takes the tag of the highest layer it touches.
7. Write **Phase N: Polish** with the number after the last story: the evidence capture task and the traceability task, both `none`. Do not add a final verify task: `implement.verify` runs it.
8. Write **Dependencies & Execution Order** and **Implementation Strategy** (the MVP is the P1 story). Keep each to a few lines.
9. Check, and fix what fails:
   - every P1 scenario id is in at least one test task and one acceptance row;
   - every scenario id of the spec is in the table or under `## Not automated`, and no id here is missing from the spec;
   - every path matches `owned_paths`, `docs/evidence/<key>/**` or `docs/traceability/<key>.md`;
   - every task has one tag, and every story phase has test tasks in the `tdd_mode` order.
10. Run `Update-ArtifactIndex.ps1 -Path <FEATURE_DIR>/acceptance-tests.md,<FEATURE_DIR>/tasks.md`.

## Standalone mode
Run `pwsh -File .agent/workflow/scripts/Get-FeaturePrerequisites.ps1 -RequireSpec -RequirePlan`, then follow the steps. Print the count per tag.

## Return envelope
```text
status: pass | blocked
phase_completed: execution.tasks
critical_gaps: [scenarios without a tier or test task, paths outside owned_paths, requirements without a scenario]
artifacts_touched: [FEATURE_DIR/acceptance-tests.md, FEATURE_DIR/tasks.md]
task_count: <n>
per_phase: <phase>=<n>, …
tags: none=N build-only=N unit-managed=N unit-native=N integration-db=N ui-automation=N acceptance-full=N
```

## Next
`execution.refine_tasks` when enabled, then `execution.analyze`.

## Never
- Never make tests optional. Principle III is non-negotiable.
- Never map a UI-only outcome to a unit test that fakes the window.
- Never add a task for a file outside `owned_paths`. List it as a critical gap that needs a `contract-change` issue.
- Never renumber tasks that a wave already completed.
