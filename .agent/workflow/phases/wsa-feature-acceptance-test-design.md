# WSA Feature — Acceptance Test Design

Map each acceptance scenario in the spec to one named test in the right test project, and write the traceability table `FEATURE_DIR/acceptance-tests.md`.

Phase id: `execution.acceptance_test_design`.

## Inputs

| Input | Source |
| --- | --- |
| `FEATURE_DIR`, `WORKTREE` | `context-pack.md` or `Get-FeaturePrerequisites.ps1 -RequireSpec -RequirePlan` |
| spec.md | User stories, Gherkin blocks (`US<n>-AC<m>`), Edge Cases, MVP ids (T01–T10, CO-/MD-/IN-/AC-) |
| plan.md | Project Structure (production folders), layer assignment per story |
| test-profile.md | Runnable tiers and status |
| test-infra-proposal.md | Present only when the foundational test-infra gate approved it |
| `$ARGUMENTS` | `scaffold` (optional) |
| Conventions | [gherkin-conventions.md](../gherkin-conventions.md), `.agent/rules/test-conventions.md` |

## Outputs

- `FEATURE_DIR/acceptance-tests.md`, from [templates/acceptance-tests-template.md](../templates/acceptance-tests-template.md).
- With `scaffold` and user approval only: failing test stubs in the worktree, inside `owned_paths`.

## Steps

1. Extract every P1 scenario. Add the P2 scenarios that reuse a P1 fixture with no new harness (cheap).
   - When a story has prose criteria instead of Gherkin, rewrite them as a scenario with the next free `US<n>-AC<m>` id.
   - Record the rewrite as a gap for the spec.
2. Skip non-functional statements that have no observable outcome. List them under `## Not automated` with the reason.
3. Choose the test tier for each scenario. Use the lowest tier that observes the outcome.

   | Outcome observed in | Project | Shape |
   | --- | --- | --- |
   | Pure managed logic (Money, validators, mappers) | `tests/managed/Workshop.Core.Tests/<ProdFolder>/` | NUnit `[Test, Category("Unit"), Description("US1-AC1")]` in `<Class>Tests`, Osherove name `Method_State_Expected` |
   | Database state through Npgsql / migrations | `tests/managed/Workshop.Data.Tests/<ProdFolder>/` | NUnit `[Test, Category("Integration"), Description("US1-AC1")]`, behaviour name, WSA-05 `TestDb` fixture |
   | Native logic (posting rules, formatting, bridge marshaling) | `tests/native/Workshop.Native.Tests/<ProdFolder>/` | `TEST_CLASS(<Class>Tests)` + `TEST_METHOD(...)` with `BEGIN_TEST_METHOD_ATTRIBUTE` / `TEST_METHOD_ATTRIBUTE(L"Scenario", L"US1-AC1")` and trait `L"Unit"` or `L"Integration"` |
   | Window, dialog, menu, status bar | `tests/managed/Workshop.Acceptance/<Area>/` | NUnit `[Test, Category("UI"), Description("US1-AC1")]`, WSA-07 `AppSession` + page objects; MFC controls by resource ID, WinForms by `Name` |
   | Full MVP acceptance test (T01–T10) | `tests/managed/Workshop.Acceptance/Txx_<Name>/` (WSA-19 owns `E2E/`) | `T<nn>_<Short_Name>` class |

4. Name each test:
   - Unit: `Method_State_Expected`.
   - Integration and UI: `Subject_Condition_Outcome`, for example `Posting_DemandAboveStockAcrossTwoLines_IsRejected`.
   - Keep the `US<n>-AC<m>` id in `Description` / the attribute, never in the name.
5. Check that each test file path is inside `workflow.json` → `owned_paths`. List each outside path as a critical gap that needs a `contract-change` issue.
6. Write `acceptance-tests.md`:
   - The table `AC ID | MVP id | Tier | Test (class.method) | File | Status`. The status is `planned` or `scaffold`.
   - Then one `Feature:` Gherkin block with the scenarios in spec order.
7. When `test-infra-proposal.md` exists, check that its placeholders are filled (project, fixture, area filter). Do not copy its tasks into tasks.md; `sdd-tasks` does that.
8. Run `Update-ArtifactIndex.ps1 -Path <FEATURE_DIR>/acceptance-tests.md`, then `Sync-WorkflowRevisions.ps1`.
9. Scaffold. Only when `$ARGUMENTS` has `scaffold` **and** the user approved it in chat:
   - Create the files from step 6 with one stub per scenario.
   - Managed stubs call `Assert.Fail("RED: US1-AC1")`. Native stubs call `Assert::Fail(L"RED: US1-AC1")`.
   - Add no production code.
   - Set the status of each stubbed row to `scaffold`.

## Orchestrator mode

- Paths come from `context-pack.md`. Reasoning goes to `.scratchpad/execution.acceptance_test_design.md`.
- Do not scaffold in orchestrator mode unless the parent prompt carries the user's approval text.
- Chat gets the envelope only.

## Standalone mode

Ask once whether to scaffold after the table is written. Report the count per tier.

## Return envelope

```text
status: pass | fail | blocked
phase_completed: execution.acceptance_test_design
critical_gaps: [scenarios without a tier, paths outside owned_paths, prose AC rewritten]
artifacts_touched: [FEATURE_DIR/acceptance-tests.md, <stub paths>]
acceptance_tests_path: <abs path>
scaffold_paths: [paths | none]
counts: unit-managed=N unit-native=N integration-db=N ui-automation=N acceptance-full=N
```

## Next

`execution.tasks` (`sdd-tasks`). It reads the table to name the test tasks.

## Never

- Never put scenario ids in code comments. Use the `Description` attribute or trait.
- Never map a UI-only outcome to a unit test that fakes the window.
- Never scaffold outside `owned_paths`.
