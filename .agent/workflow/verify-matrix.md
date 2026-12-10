# Verify matrix

This table maps each `[test-impact:<tag>]` to the command that verifies it. `wsa-feature-implement-verify` runs the command for the **highest** tag among the tasks completed in a batch.

Precedence, highest first: `acceptance-full` > `ui-automation` > `integration-db` > `unit-native` = `unit-managed` > `build-only` > `none`.

Run every command from the feature **worktree** root after dot-sourcing `FEATURE_DIR/feature-env.ps1`. That script sets `WSA_FEATURE_DIR`, `WSA_CATALOG_DB` and `WSA_TEST_DB_PREFIX`, so parallel features never share a database.

`build/build.ps1` is the interface that WSA-02 defines: `-Configuration Debug|Release [-Clean] [-Test] [-Integration] [-Filter <expr>]`. It always builds x86. Until WSA-02 lands, a feature that needs it is blocked on WSA-02.

| Tag | Use when | Command (Debug unless the step says both) |
| --- | --- | --- |
| `none` | Docs, specs, workflow artifacts | none |
| `build-only` | Project files, props, resources, or headers with no behaviour | `pwsh -File build/build.ps1 -Configuration Debug` |
| `unit-managed` | Pure managed logic (validators, Money, mappers) | `pwsh -File build/build.ps1 -Configuration Debug -Test -Filter "TestCategory=Unit&FullyQualifiedName~<Class>"` |
| `unit-native` | Pure native logic (posting rules, formatting, bridge marshaling) | `pwsh -File build/build.ps1 -Configuration Debug -Test -Filter "<TestClass>"`. The script forwards it to vstest `/TestCaseFilter`. |
| `integration-db` | Anything that touches PostgreSQL through Npgsql or COM ADO/psqlODBC; migrations | `pwsh -File build/build.ps1 -Configuration Debug -Test -Integration -Filter "TestCategory=Integration&FullyQualifiedName~<Area>"` |
| `ui-automation` | MFC dialogs, WinForms forms, menus, status bar | `pwsh -File .agent/workflow/scripts/Invoke-UiLock.ps1 -Owner <WSA-nn> -Command 'pwsh -File build/build.ps1 -Configuration Debug -Test -Integration -Filter "TestCategory=UI&FullyQualifiedName~<Area>"'` |
| `acceptance-full` | Final verify of a cross-stack ticket; WSA-19/21 | `Invoke-UiLock.ps1 -Owner <WSA-nn> -Command 'pwsh -File tools/run-acceptance.ps1 -Configuration Debug -Candidate (git rev-parse HEAD)'` and the same for Release |

## Rules
- Scope runs with `-Filter` to the tests that the batch added or changed. Never run the whole suite unfiltered inside the RED/GREEN loop.
- A wave's final verify runs the feature filter once in Debug. `release.tech_lead_review` requires a fresh Debug **and** Release build, plus the feature filter.
- `ui-automation` and `acceptance-full` always run under `Invoke-UiLock.ps1`. So does any `integration-db` run that registers or activates the COM session server (tasks in `Workshop.ComServices` or tests with `TestCategory=Com`): COM registration is per machine. `-Command` is one string, for example `-Command 'pwsh -File build/build.ps1 -Configuration Debug -Test -Integration -Filter "TestCategory=Com"'`. Another workflow holding the lock is not a failure: wait up to `config.json` → `ui_lock.timeout_minutes`, then return `blocked: ui-lock`.
- After each verify, record `test_session.last_verify_command`, `last_impact`, `last_build` and `db_ready` in `workflow-state.json`.
- Expected RED (wave test tasks before implementation) counts as `pass` only when the failing tests are exactly the new ones and fail for the asserted reason, not because of a build error.

## Classification heuristics (used by `wsa-feature-unit-test-scope`)
- Test task under `tests/managed/Workshop.Core.Tests` → `unit-managed`. Under `tests/native/Workshop.Native.Tests` with trait `Unit` → `unit-native`.
- Under `tests/managed/Workshop.Data.Tests`, or a native test with trait `Integration` → `integration-db`.
- Under `tests/managed/Workshop.Acceptance` (except `E2E/`) → `ui-automation`. `E2E/` and `Txx_*` → `acceptance-full`.
- An implementation task takes the tag of the test that proves it. When no test proves it, use the highest layer it touches: `.rc`/dialog/form → `ui-automation`; `db/` or a data-access class → `integration-db`; posting/common/bridge logic → `unit-native` or `unit-managed`; `.vcxproj`/`.csproj`/props → `build-only`.
- Docs, `docs/evidence/**`, `docs/traceability/**` → `none`.
