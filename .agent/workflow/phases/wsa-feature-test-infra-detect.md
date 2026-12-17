# WSA Feature — Test Infra Detect

Detect which test tiers this ticket can use in its worktree and write `FEATURE_DIR/test-profile.md` with the exact verify commands.

Phase id: `design.test_infra_detect`. Usually short-circuited with `design.plan` (`design-plan-detect`).

## Inputs

| Input | Source |
| --- | --- |
| `FEATURE_DIR`, `WORKTREE`, `REPO_ROOT` | `context-pack.md` (orchestrator) or `scripts/Get-FeaturePrerequisites.ps1 -PathsOnly` (standalone) |
| `layers`, `profile`, `test_projects`, `primary_verification`, `ui_surface`, `owned_paths`, `environment`, `foundational_test_infra`, `depends_on` | `FEATURE_DIR/workflow.json` |
| Profile catalog entry | `.agent/workflow/profiles/<profile>.json` (cross-stack: each id in `layers`) |
| Commands | [verify-matrix.md](../verify-matrix.md) |
| plan.md | `FEATURE_DIR/plan.md`, "Project Structure" and "Verification" sections, when present |

When `workflow.json` is missing, stop and return `blocked` with "run intake first".

## Outputs

- `FEATURE_DIR/test-profile.md`, from [templates/test-profile-template.md](../templates/test-profile-template.md).
- `workflow-state.json` → `test_session.status` and `test_session.db_ready`.
- No source edits. No test runs beyond the reachability probes in step 5.

## Steps

1. Read `workflow.json` and the profile JSON of each layer.
2. Probe the worktree for the build entry points. Record each as `present` or `absent`, with the path:
   - `Workshop.sln`.
   - `build/build.ps1` (WSA-02). Read its `param()` block to confirm `-Configuration`, `-Test`, `-Integration` and `-Filter`.
   - `build/Directory.Build.props` and its `Test` property block (WSA-07).
3. Probe each project in `test_projects`. Record whether the project file exists (`*.csproj` / `*.vcxproj`) and the folder this ticket would use, mirroring the production folder.

   | Project | Harness evidence to look for |
   | --- | --- |
   | `tests/managed/Workshop.Core.Tests` | NUnit reference, `Category("Unit")` examples |
   | `tests/managed/Workshop.Data.Tests` | WSA-05 `TestDb` fixture (creates `$env:WSA_TEST_DB_PREFIX<guid8>`), `Category("Integration")` |
   | `tests/managed/Workshop.Acceptance` | WSA-07 `Harness/AppSession`, `MainWindow` page object, FlaUI package pin, `Smoke/` tests |
   | `tests/native/Workshop.Native.Tests` | `CppUnitTest.h`, a `tests/native/TestDb.h` helper for integration traits |

4. Probe the fixtures:
   - `tools/reset-fixtures.ps1`, `db/fixtures/**`, `tests/Fixtures/**`.
   - The `docs/testing.md` control-ID / `Name` conventions. Only required when `ui_surface: true`.
5. Probe PostgreSQL. Do not create or drop databases here.
   - `Get-Command psql`. If it is present, run `psql -d postgres -At -c "select version()"`.
   - Check the 32-bit psqlODBC driver that the native data path uses: `Get-ItemProperty 'HKLM:\SOFTWARE\WOW6432Node\ODBC\ODBCINST.INI\ODBC Drivers' | Select-Object 'PostgreSQL Unicode'` must report `Installed`. A 64-bit-only driver does not count.
   - Record `db_ready: true` only when the query returns PostgreSQL 18.x **and**, when any layer is `native-data`, `native-core` or `cross-stack`, the 32-bit driver is installed. Otherwise add a `critical_gaps` line naming what is missing.
6. Map dependency harnesses. For each of WSA-02, WSA-05 and WSA-07 whose harness is absent, check the issue state:
   - Run `gh issue view <n> --json state`.
   - If the issue is not closed or its files are absent, add a `critical_gaps` line: `harness from WSA-0x (#n) not merged: <missing path>`.
7. Graph enrichment (optional). When the context pack's `GRAPH:` is not `none`, run `graphify query "<area> classes and their callers" --graph <GRAPH>` to list the production types under `src/` that this ticket's tests target, and name them next to their test folder under `## Test projects` in test-profile.md. Never replace a probe result from steps 2–6 with a graph guess. The graph does not cover `tests/`, so it cannot prove that a test project exists.
8. Decide the status:

   | Status | Rule |
   | --- | --- |
   | `ready` | `primary_verification` is `none` (docs profile: no probing needed), or every tier in it has a present project, a present harness and a runnable command. `db_ready` is true whenever `integration-db`, `ui-automation` or `acceptance-full` is listed. |
   | `partial` | `build.ps1` exists and at least one tier is runnable, but another tier is missing a project, a harness or the database. |
   | `missing` | No `build.ps1`, or no listed tier is runnable. |

9. Write `test-profile.md` from the template:
   - Fill the command for each tier from the verify matrix with this ticket's areas as `-Filter` values (derive `<Area>` from `owned_paths`, for example `Items`).
   - Fill the database names from `environment`.
   - List every absent artifact under `## Gaps`.
10. Run `pwsh -File .agent/workflow/scripts/Update-ArtifactIndex.ps1 -Path <FEATURE_DIR>/test-profile.md`.
11. Update `workflow-state.json` → `test_session`: `status`, `db_ready`, `profile`. Do not touch other keys.
12. Run `pwsh -File .agent/workflow/scripts/Sync-WorkflowRevisions.ps1 -FeatureDir <FEATURE_DIR>`.
13. Build `proposal_summary` (3–6 bullets) when the status is `partial` or `missing`. Name the tasks that would close each gap, inside `owned_paths` only.

## Test infra proposal (parent gate)

The parent runs `design.test_infra_proposal` when the status is `partial` or `missing` and `foundational_test_infra: true`.

- **Gate mode `mandatory_when_partial`**: the parent shows `proposal_summary` and asks: approve / reject / defer.
- **Approve**:
  - A worker writes `FEATURE_DIR/test-infra-proposal.md` from [templates/foundational-test-infra.tasks.md](../templates/foundational-test-infra.tasks.md) and fills the placeholders from `test-profile.md`.
  - The parent records the gate with `Complete-Unit.ps1 -Phase design.test_infra_proposal -Gate test_infra_proposal -GateStatus approve`.
- **Gap owned by another ticket (WSA-02/05/07 not merged)**: do not propose to build that harness here. Set the gate to `defer` and record the blocking issue with `Add-ContextPackDecision.ps1`.

## Orchestrator mode

- Paths come from `context-pack.md`. Do not run setup scripts that create a second FEATURE_DIR.
- Write reasoning to `FEATURE_DIR/.scratchpad/design.test_infra_detect.md`.
- Chat gets the envelope only.

## Standalone mode

Resolve paths with `Get-FeaturePrerequisites.ps1 -PathsOnly`. Print the status and the gap list, then stop. Do not write `test-infra-proposal.md` without the user's approval.

## Return envelope

```text
status: ready | partial | missing
phase_completed: design.test_infra_detect
critical_gaps: [missing harness / dependency lines]
artifacts_touched: [FEATURE_DIR/test-profile.md, FEATURE_DIR/workflow-state.json]
test_profile_path: <abs path>
db_ready: true | false
foundational_test_infra: true | false
proposal_summary: [bullets | none]
```

## Next

- `ready` → `design.architect_review`.
- `partial` / `missing` → `design.test_infra_proposal` (parent human gate).

## Never

- Never create, migrate or drop a PostgreSQL database in this phase.
- Never run the UI tests here. They need the desktop UI lock and a built app.
- Never mark `ready` on the basis of a project name alone. Confirm the harness file exists.
