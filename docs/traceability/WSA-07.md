# Traceability: WSA-07 — Acceptance test harness — UI automation, fixture reset and controlled fault hooks

**Issue**: #8 | **Branch**: `wsa-07-acceptance-test-harness-ui` | **Candidate**: `0a4f0c1` (Phase 7, before the WSA-04 rebase and Phase 8)

State on 2026-12-15: US2-AC1, AC2, AC3 and AC7 wait for WSA-04 (Phase 8, T039 to T052). The interim verify (T036) is not complete: the Debug `Startup` regression run has one failed test, and the Debug `Shell` run and the full Release UI row were not run (see `verify-before-wsa04.log`, `build-tests-known-red.txt`).

Tests are classes of `tests/managed/Workshop.Acceptance` (`Harness/Tests`, `Smoke`), `tests/managed/Workshop.Core.Tests/Testing` and `tests/native/Workshop.Native.Tests/Interop`. Evidence files are under `docs/evidence/WSA-07/`. Issue #8 acceptance criteria: AC1 smoke test, AC2 `diag.selftest:fail` on both sides, AC3 Release binaries free of hooks, AC4 reset preview and refusal of `postgres`, AC5 two instances.

| Requirement | Scenario | Test | Evidence |
| --- | --- | --- | --- |
| FR-001, FR-004; T10; #8 AC1 | US1-AC1 | `Acceptance/SmokeTests/Smoke_OpenHelloAndClose_ApplicationExitsWithCodeZero` | `smoke-runs.log` (3 runs, each within 60 s, SC-001), `ci-gap.txt` |
| FR-002 | US1-AC2 | `Acceptance/HarnessBehaviourTests/MainWindow_NoCompanyOpen_ReportsTitleAndSessionState` | `fault-hook-runs.log` (Harness UI run, 8 of 8) |
| FR-002, FR-003, FR-014 | US1-AC3 | `Acceptance/HarnessBehaviourTests/HelloDiagnostic_NativeCallbackTriggered_ConfirmationIsFoundAndAcknowledged` | `fault-hook-runs.log` |
| FR-005; SC-002 | US1-AC4 | `Acceptance/HarnessBehaviourTests/FailedCheck_HelloDoesNotOpen_KeepsScreenshotAndLog` | `fault-hook-runs.log`, `failure-sample/` |
| FR-005 | US1-AC5 | `Acceptance/HarnessBehaviourTests/CheckEnd_InstanceDoesNotClose_EndsOnlyItsOwnInstanceAndFails` | `fault-hook-runs.log` |
| FR-005; SC-002 | US1-AC6 | `Acceptance/HarnessBehaviourTests/MainWindowWait_NoWindowAppears_FailsCheckWithEvidence` | `fault-hook-runs.log`, `failure-sample/` |
| FR-007, FR-010, FR-015; T02, T06; #8 AC2 | US2-AC1 | `Acceptance/SelfTestFaultTests/SelfTest_FaultSetToFail_ExitsTwelveAndLogsBothSides` (T039) | waiting for WSA-04 (Phase 8); result goes to `fault-log-lines.log` (T051) |
| FR-007, FR-015 | US2-AC2 | `Acceptance/SelfTestFaultTests/SelfTest_FaultSetToDelay_HoldsEachSideThenPasses` (T039) | waiting for WSA-04 (Phase 8) |
| FR-007, FR-015; T09 | US2-AC3 | `Acceptance/SelfTestFaultTests/SelfTest_BlockedPointReleased_LeavesAfterSignalAndPasses` (T039) | waiting for WSA-04 (Phase 8) |
| FR-007, FR-009; T02, T06, T09 | US2-AC4 (native) | `Native.Tests/FaultPointHookTests/Reach_BlockNeverSignalled_ReturnsInjectedCodeAfterTimeout` | `fault-hook-runs.log` |
| FR-007, FR-009; T02, T06, T09 | US2-AC4 (managed) | `Core.Tests/Testing.FaultPointsTests/Reach_BlockNeverSignalled_ThrowsInjectedCodeAfterTimeout` | `fault-hook-runs.log` |
| FR-007 | US2-AC5 (native) | `Native.Tests/FaultPointHookTests/Reach_UnknownOrMalformedSetting_ReturnsZero` | `fault-hook-runs.log` |
| FR-007 | US2-AC5 (managed) | `Core.Tests/Testing.FaultPointsTests/Reach_UnknownOrMalformedSetting_DoesNothing` | `fault-hook-runs.log` |
| FR-007 | US2-AC5 (UI) | `Acceptance/SelfTestFaultTests/SelfTest_UnknownOrMalformedFaults_Passes` | `fault-hook-runs.log` |
| FR-007, FR-011, FR-017 | US2-AC6 | `Acceptance/ReleaseFaultSettingsTests/Release_StartupFaultSettings_AreIgnored` | `fault-hook-runs.log` (Release, narrowed filter, 4 of 4) |
| FR-011; #8 AC3 | US2-AC7 | `Acceptance/ReleaseBinaryScanTests/Scan_ReleaseProductBinaries_FindsNoFaultHookText` (T040) | waiting for WSA-04 (Phase 8); starting state in `release-scan-before.txt`; result goes to `release-scan-after.txt` and `dumpbin-exports.txt` (T051) |
| FR-010 | US2-AC8 | `Acceptance/SelfTestFaultTests/SelfTest_BlockOutlastsWatchdog_ExitsTwelveWithoutInjectedCode` | `fault-hook-runs.log` |
| FR-008, FR-009; T02, T06, T09 | US2-AC9 (native) | `Native.Tests/FaultPointHookTests/Reach_AllNamesSetToFail_ReturnsInjectedCodeForEach` | `fault-hook-runs.log` |
| FR-008, FR-009; T02, T06, T09 | US2-AC9 (managed) | `Core.Tests/Testing.FaultPointsTests/Reach_AllNamesSetToFail_ThrowsInjectedCodeForEach` | `fault-hook-runs.log` |
| FR-012, FR-013; #8 AC4 | US3-AC1 | `Acceptance/FixtureResetTests/Preview_ListedAndForeignDatabases_ListsAndRefusesWithoutChange` | `fixture-reset.log` |
| FR-012; T01 | US3-AC2 | `Acceptance/FixtureResetTests/Reset_ListedFixture_RemovesDatabaseAndEntryAndKeepsCatalog` | `fixture-reset.log` |
| FR-012; #8 AC4 | US3-AC3 | `Acceptance/FixtureResetTests/Reset_LimitedToServerDatabase_IsRefused` | `fixture-reset.log` (also the `-WhatIf -Database postgres` run) |
| FR-012 | US3-AC4 | `Acceptance/FixtureResetTests/Reset_EntriesOutsideNamingRule_AreLeftAndRunFails` | `fixture-reset.log` |
| FR-012 | US3-AC4 (drop rule, WSA-05 cases) | `Acceptance/FixtureResetTests/DropRule_Wsa05Cases_MatchExpected` | `fixture-reset.log` |
| FR-012 | US3-AC4 (trailing line feed) | `Acceptance/FixtureResetTests/DropRule_NameWithTrailingLineFeed_IsNotDroppable` | `fixture-reset.log` |
| FR-012 | US3-AC4 (line break in name) | `Acceptance/FixtureResetTests/Reset_DatabaseNameWithLineBreak_IsRefusedAndOtherDatabaseSurvives` | `fixture-reset.log` |
| FR-012 | US3-AC5 | `Acceptance/FixtureResetTests/Reset_UnlistedDatabase_IsKept` | `fixture-reset.log` |
| FR-012; T02 | US3-AC6 | `Acceptance/FixtureResetTests/Reset_EntryWithoutDatabase_IsCleared` | `fixture-reset.log` |
| FR-012 | US3-AC7 | `Acceptance/FixtureResetTests/Reset_ServerUnreachable_FailsAndChangesNothing` | `fixture-reset.log` |
| FR-012 (real catalog, no grant) | US3-AC7 | `Acceptance/FixtureResetTests/RealCatalog_OwnedByAppRoleWithoutGrant_ReportsErrorAndChangesNothing` | `fixture-reset.log`, `real-catalog-reset.log` |
| FR-012 (real catalog, owner grant) | US3-AC7 | `Acceptance/FixtureResetTests/RealCatalog_OwnedByAppRoleAfterOwnerGrant_PreviewsAndRemovesFixture` | `fixture-reset.log`, `real-catalog-reset.log` |
| FR-012 | US3-AC8 | `Acceptance/FixtureResetTests/Reset_DatabaseInUse_KeepsItsEntryAndRunFails` | `fixture-reset.log` |
| FR-012 | US3-AC9 | `Acceptance/FixtureResetTests/Reset_RerunAfterFailedDrop_RemovesTheRest` | `fixture-reset.log` |
| FR-013 | US3-AC10 | `Acceptance/FixtureResetTests/Preview_NoCatalogDatabase_ReportsNothingAndCreatesNothing` | `fixture-reset.log` (also the plain `-WhatIf` run) |
| FR-013 | US3-AC10 (no catalog, with limit) | `Acceptance/FixtureResetTests/Run_NoCatalogWithDatabaseLimit_RefusesFailingNameAndReportsNothingForPassingName` | `fixture-reset.log` |
| FR-012; T01 | US3-AC11 | `Acceptance/FixtureResetTests/Reset_CatalogWithoutCompanyTable_ReportsNothingAndChangesNothing` | `fixture-reset.log` |
| FR-012 | US3-AC12 | `Acceptance/FixtureResetTests/Reset_LimitedToOneDatabase_RemovesOnlyThatOne` | `fixture-reset.log` |
| FR-012 | US3-AC13 | `Acceptance/FixtureResetTests/Reset_LimitedToUnlistedDatabase_IsRefused` | `fixture-reset.log` |
| FR-012 | US3-AC14 | `Acceptance/FixtureResetTests/Reset_CatalogListsItself_RefusesItAsTheCatalog` | `fixture-reset.log` |
| FR-013 | US3-AC3 (preview of a refused name) | `Acceptance/FixtureResetTests/Preview_LimitedToRefusedDatabase_PrintsRefusedAndSucceeds` | `fixture-reset.log` |
| FR-013 | US3-AC1 (catalog argument) | `Acceptance/FixtureResetTests/Constructor_NullOrEmptyCatalog_ThrowsArgumentException` | `fixture-reset.log` |
| FR-013 | US3-AC1 (catalog argument beats the environment) | `Acceptance/FixtureResetTests/Preview_CatalogInEnvironmentDiffers_UsesTheCatalogArgument` | `fixture-reset.log` |
| FR-006; T06; #8 AC5 | US4-AC1 | `Acceptance/TwoInstancesTests/TwoInstances_FirstClosed_SecondKeepsRunning` | `fault-hook-runs.log` (Harness UI run) |
| FR-007 | FR-007 build | `MSBuild Workshop.sln /t:Rebuild /p:Configuration=Debug /p:Test=false`, then `build.ps1 -Configuration Debug -Clean` | `verify-before-wsa04.log` |
| FR-012 (real-catalog recheck) | T053 | `FixtureResetTests/RealCatalog_*` run against a catalog owned by `workshop_app` | `real-catalog-reset.log`: with no grant preview and reset end with `ERROR`, exit 2, and change nothing; after `GRANT SELECT, DELETE ON company TO workshop_provisioner` by the owner they give `WOULD-REMOVE` and `REMOVED`, exit 0. No merged code migrates `wsa_catalog` yet (provisioning is WSA-08, issue #9) |

## Not automated

| Requirement | Scenario | Manual evidence |
| --- | --- | --- |
| FR-003; SUC001, SUC002 | `docs/testing.md` content (`WSA_FAULTS`, code 9001, preview and reset use, the warning that a reset without `-Database` removes every listed company, the grant for an app-migrated catalog) | Review of `docs/testing.md` at the tech lead review |
| SC-005 | A feature ticket adds a check or a fault call by the guide | Review of `docs/testing.md` at the tech lead review |
| #8 AC1 (CI part) | Smoke test in the `integration` job | `ci-gap.txt`: no hosted CI (ADR-0002) |
| FR-002 | Resource-ID lookup in a native dialog | None yet; the first ticket that adds a resource-backed dialog proves it |
