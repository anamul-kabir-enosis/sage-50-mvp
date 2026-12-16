# Traceability: WSA-07 — Acceptance test harness — UI automation, fixture reset and controlled fault hooks

**Issue**: #8 | **Branch**: `wsa-07-acceptance-test-harness-ui` | **Verified code commit**: `11df87f`, with the evidence-only commit that follows it (rebased on `developemnt` a523bef; Phase 8 done)

State on 2026-12-15: all 30 scenarios have a test and a passing run. US2-AC1, AC2, AC3 and AC7 turned green in Phase 8 (T039 to T052). The mouse-driven regression rows were **held back by operator decision** ("Skip mouse tests"): the Debug `Startup` row (24 tests, WSA-03 Debug behaviour and the startup fault points through the edited launcher), the Debug `Shell` row (2 tests, the shell test host through the new `Test` property) and the Release-named `SessionStatusReleaseTests` (3 tests, WSA-04) of the full Release UI row. They are listed in `verify/held-back.txt`; T036 stays open for the same reason.

Tests are classes of `tests/managed/Workshop.Acceptance` (`Harness/Tests`, `Smoke`), `tests/managed/Workshop.Core.Tests/Testing` and `tests/native/Workshop.Native.Tests/Interop`. Evidence files are under `docs/evidence/WSA-07/`. Issue #8 acceptance criteria: AC1 smoke test, AC2 `diag.selftest:fail` on both sides, AC3 Release binaries free of hooks, AC4 reset preview and refusal of `postgres`, AC5 two instances.

| Requirement | Scenario | Test | Evidence |
| --- | --- | --- | --- |
| FR-001, FR-004; T10; #8 AC1 | US1-AC1 | `Acceptance/SmokeTests/Smoke_OpenHelloAndClose_ApplicationExitsWithCodeZero` | `smoke-runs.log` (3 runs, each within 60 s, SC-001), `ci-gap.txt` |
| FR-002 | US1-AC2 | `Acceptance/HarnessBehaviourTests/MainWindow_NoCompanyOpen_ReportsTitleAndSessionState` | `fault-hook-runs.log` (Harness UI run, 8 of 8) |
| FR-002, FR-003, FR-014 | US1-AC3 | `Acceptance/HarnessBehaviourTests/HelloDiagnostic_NativeCallbackTriggered_ConfirmationIsFoundAndAcknowledged` | `fault-hook-runs.log` |
| FR-005; SC-002 | US1-AC4 | `Acceptance/HarnessBehaviourTests/FailedCheck_HelloDoesNotOpen_KeepsScreenshotAndLog` | `fault-hook-runs.log`, `failure-sample/` |
| FR-005 | US1-AC5 | `Acceptance/HarnessBehaviourTests/CheckEnd_InstanceDoesNotClose_EndsOnlyItsOwnInstanceAndFails` | `fault-hook-runs.log` |
| FR-005; SC-002 | US1-AC6 | `Acceptance/HarnessBehaviourTests/MainWindowWait_NoWindowAppears_FailsCheckWithEvidence` | `fault-hook-runs.log`, `failure-sample/` |
| FR-007, FR-010, FR-015; T02, T06; #8 AC2 | US2-AC1 | `Acceptance/SelfTestFaultTests/SelfTest_FaultSetToFail_ExitsTwelveAndLogsBothSides` (T039) | `verify/08-ui-Harness-Debug.log` (11 of 11), `fault-log-lines.log`; red run before the fix: 3 of 5 `SelfTestFaultTests` failed with "RED: no managed ..." |
| FR-007, FR-015 | US2-AC2 | `Acceptance/SelfTestFaultTests/SelfTest_FaultSetToDelay_HoldsEachSideThenPasses` (T039) | `verify/08-ui-Harness-Debug.log`, `fault-log-lines.log` |
| FR-007, FR-015; T09 | US2-AC3 | `Acceptance/SelfTestFaultTests/SelfTest_BlockedPointReleased_LeavesAfterSignalAndPasses` (T039) | `verify/08-ui-Harness-Debug.log`, `fault-log-lines.log` |
| FR-007, FR-009; T02, T06, T09 | US2-AC4 (native) | `Native.Tests/FaultPointHookTests/Reach_BlockNeverSignalled_ReturnsInjectedCodeAfterTimeout` | `fault-hook-runs.log` |
| FR-007, FR-009; T02, T06, T09 | US2-AC4 (managed) | `Core.Tests/Testing.FaultPointsTests/Reach_BlockNeverSignalled_ThrowsInjectedCodeAfterTimeout` | `fault-hook-runs.log` |
| FR-007 | US2-AC5 (native) | `Native.Tests/FaultPointHookTests/Reach_UnknownOrMalformedSetting_ReturnsZero` | `fault-hook-runs.log` |
| FR-007 | US2-AC5 (managed) | `Core.Tests/Testing.FaultPointsTests/Reach_UnknownOrMalformedSetting_DoesNothing` | `fault-hook-runs.log` |
| FR-007 | US2-AC5 (UI) | `Acceptance/SelfTestFaultTests/SelfTest_UnknownOrMalformedFaults_Passes` | `fault-hook-runs.log` |
| FR-007, FR-011, FR-017 | US2-AC6 | `Acceptance/ReleaseFaultSettingsTests/Release_StartupFaultSettings_AreIgnored` | `fault-hook-runs.log`, `verify/09-ui-Release-narrowed.log` (Release, narrowed to the 4 tests that need no mouse, 4 of 4) |
| FR-011; #8 AC3 | US2-AC7 | `Acceptance/ReleaseBinaryScanTests/Scan_ReleaseProductBinaries_FindsNoFaultHookText` (T040) | `verify/05-unit-managed-ReleaseBinaryScanTests-Release.log` (1 of 1); starting state in `release-scan-before.txt` (14 term hits in 4 binaries), result in `release-scan-after.txt` (0 terms in 10 binaries) and `dumpbin-exports.txt` |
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
| FR-007 | FR-007 build | `MSBuild Workshop.sln /t:Rebuild /p:Configuration=Debug /p:Test=false`, then `build.ps1 -Configuration Debug -Clean` | `build-test-false.log` (0 warnings, 0 errors; hooks back in `out/Debug` afterwards) |
| FR-012 (real-catalog recheck) | T053 | `FixtureResetTests/RealCatalog_*` run against a catalog owned by `workshop_app` | `real-catalog-reset.log`: with no grant preview and reset end with `ERROR`, exit 2, and change nothing; after `GRANT SELECT, DELETE ON company TO workshop_provisioner` by the owner they give `WOULD-REMOVE` and `REMOVED`, exit 0. No merged code migrates `wsa_catalog` yet (provisioning is WSA-08, issue #9) |

## Phase 8 verify and rows held back

Results of the final verify are in `verify/summary.txt` and the numbered logs, taken fresh at HEAD `11df87f` on 2026-12-15 (the `implement.verify` batch `final`, all rows green; the build tests are `13-build-tests.log`, 32 of 32, exit code 0, and `build-tests-known-red.txt`). The Debug and Release `Interop` unit rows are `10-` and `11-`. Held back by operator decision, not run:

| Row | Tests not run | Scenarios they would cover |
| --- | --- | --- |
| Debug `Startup` regression | `Startup/` classes except `StartupReleaseTests` (24) | WSA-03 Debug behaviour; the startup fault points (`launcher.unhandled_error`, `launcher.log_folder_unavailable`, `shell.start_failure`, `view.hello_open_failure`) after T041 to T046 |
| Debug `Shell` regression | `ShellMenuTests` (2) | The shell test host after `Workshop.Shell.vcxproj` stopped defining `WSA_TEST_HOOKS` itself (Phase 4) |
| Release UI, full filter | `SessionStatusReleaseTests` (3), plus the `Startup/` and `Shell/` tests the filter also matches | WSA-04 Release checks next to US2-AC6 |

The repository has 7 Release-named UI tests (1 + 3 + 3), and `tasks.md` now says 7; 4 ran and the 3 `SessionStatusReleaseTests` are held back.

## Not automated

| Requirement | Scenario | Manual evidence |
| --- | --- | --- |
| FR-003; SUC001, SUC002 | `docs/testing.md` content (`WSA_FAULTS`, code 9001, preview and reset use, the warning that a reset without `-Database` removes every listed company, the grant for an app-migrated catalog) | Review of `docs/testing.md` at the tech lead review |
| SC-005 | A feature ticket adds a check or a fault call by the guide | Review of `docs/testing.md` at the tech lead review |
| #8 AC1 (CI part) | Smoke test in the `integration` job | `ci-gap.txt`: no hosted CI (ADR-0002) |
| FR-002 | Resource-ID lookup in a native dialog | None yet; the first ticket that adds a resource-backed dialog proves it |

## UI automation evidence ui-20261215-092447

Run on 2026-12-15 at HEAD be1ba4b under the desktop UI lock, limited to the tests that post window messages (operator decision "Skip mouse tests"). Debug 12 of 12 passed, Release 4 of 4 passed. Details, filters and the held-back rows: `docs/evidence/WSA-07/ui/ui-20261215-092447/summary.md`. No screenshots are kept (the harness screenshot shows the whole screen).

| Scenario | Test | UI evidence |
| --- | --- | --- |
| US1-AC1 | `SmokeTests/Smoke_OpenHelloAndClose_ApplicationExitsWithCodeZero` | `ui/ui-20261215-092447/Debug/Debug.trx` |
| US1-AC2 to US1-AC6 | `HarnessBehaviourTests` (5 tests) | `ui/ui-20261215-092447/Debug/Debug.trx`, `ui/ui-20261215-092447/Debug/instance-logs/` |
| US2-AC1, AC2, AC3, AC5 (UI), AC8 | `SelfTestFaultTests` (5 tests) | `ui/ui-20261215-092447/Debug/Debug.trx`, `ui/ui-20261215-092447/Debug/instance-logs/` |
| US4-AC1 | `TwoInstancesTests/TwoInstances_FirstClosed_SecondKeepsRunning` | `ui/ui-20261215-092447/Debug/Debug.trx` |
| US2-AC6 | `ReleaseFaultSettingsTests/Release_StartupFaultSettings_AreIgnored` | `ui/ui-20261215-092447/Release/Release.trx`, `ui/ui-20261215-092447/Release/instance-logs/` |
| WSA-03 Release regression | `StartupReleaseTests` (3 tests) | `ui/ui-20261215-092447/Release/Release.trx` |

The mouse-driven rows stay held back (see the section above and `summary.md`).

## Contract-change #56

Requested by WSA-08 (issue #56, FR-016..FR-024). Verified at code commit 143dbc0 on 2026-12-16; summary and logs in docs/evidence/WSA-07/cc56/ (summary.md, release-scan-cc56.txt, verify/). Tests are in tests/managed/Workshop.Core.Tests/Testing/FaultPointsTests.cs (Core), tests/managed/Workshop.Acceptance/Harness/Tests (Acceptance) and tests/native/Workshop.Native.Tests/Interop/FaultPointHookTests.cpp (Native). All rows passed; the existing rows above are unchanged.

| Requirement | Scenario | Test | Evidence |
| --- | --- | --- | --- |
| FR-016 | CC56-AC1 (managed) | Core/Testing.FaultPointsTests/Names_AfterContractChange56_EqualsTheDocumentedThirteenNames | cc56/verify/04-unit-managed-Testing-FaultPointsTests-Debug.log (26 of 26) |
| FR-016 | CC56-AC1 (native) | Native/FaultPointHookTests/Reach_AllNamesSetToFail_ReturnsInjectedCodeForEach | cc56/verify/03-unit-native-FaultPointHookTests-Debug.log (4 of 4) |
| FR-017 | CC56-AC2 | Core/Reach_ModeNotAllowedAtPoint_IsIgnored, Reach_UnknownKeyOrBadValue_IsIgnored, Reach_LastValidEntryOfPointWins, Reach_FailDelayBlockAtNewPoints_StillWork | cc56/verify/04-... |
| FR-018 | CC56-AC3 | Core/Reach_AfterCreateHold_CallsHoldAndReturns, Reach_AfterCreateFailAndHold_CallsHoldThenThrowsInjectedCode | cc56/verify/04-... |
| FR-018 | CC56-AC4 | Core/Reach_DropConnectionAndAlterCreator_CallTheirEffectOnceWithDatabaseNameAndOperationId | cc56/verify/04-... |
| FR-018 | CC56-AC5 | Core/Reach_SeamModeWithoutEffects_ThrowsInjectedCodeAndLogsWarning | cc56/verify/04-... |
| FR-017, FR-018 | CC56-AC6 | Core/Reach_MigrateAndValidateModes_AcceptedAndAlterCreatorOrFailAndHoldRejected | cc56/verify/04-... |
| FR-019 | CC56-AC7 | Core/Reach_Timeout_ThrowsFaultTimeoutExceptionAtOnce, Reach_HangThenTokenCancelled_ThrowsFaultTimeoutException, Reach_HangWithoutToken_ThrowsInjectedCodeAfterThirtySeconds, StateCheckTimesOut_TimeoutAndHang_TrueAndOtherModesFalse | cc56/verify/04-... |
| FR-020 | CC56-AC8 | Core/Reach_ValidateConsumerModes_ReturnsNormallyAndActiveModeReportsTheToken | cc56/verify/04-... |
| FR-021 | CC56-AC9 | Core/Reach_BarrierTwoParties_BothCallersPassTogether, Reach_BarrierPartiesOneSeventeenOrNotNumeric_IsIgnored | cc56/verify/04-... |
| FR-021 | CC56-AC10 | Core/Reach_BarrierLoneCaller_ThrowsInjectedCodeAfterThirtySeconds, ResetBarriers_AfterFailedRepeat_NextRepeatStartsClean | cc56/verify/04-... |
| FR-022 | CC56-AC11 | Core/CatalogRefusal_Parse_AcceptsEveryValidTargetAndPhasePair, CatalogRefusal_Parse_RejectsBeforeCreateWithReadyOrFailedAndOtherValues | cc56/verify/04-... |
| FR-022 | CC56-AC12 | Acceptance/CatalogRefusalTests/Install_BeforeCreateAll_RefusesReserveWritesOnly, Install_AfterCreateReady_RefusesMarkReadyOnly, Install_AfterCreateFailed_RefusesTheThreeFailedWrites, Install_AfterCreateAll_RefusesReadyAndFailedWritesButNotMarkProvisioning, Remove_AfterInstall_EveryWritePasses | cc56/verify/06-integration-db-CatalogRefusal-Debug.log (5 of 5, temporary catalog) |
| FR-023 | CC56-AC13 | Core/FaultRepeat_Run_DefaultsToTwentyRepeatsAndResetsBarrierThenEffectsThenCallerBeforeEach | cc56/verify/04-... |
| FR-023 | CC56-AC14 | Core/FaultRepeat_Run_FailingRepeatIsLoggedAsRepeatIOfNAndTheOriginalExceptionReachesTheCaller | cc56/verify/04-... |
| FR-024 | CC56-AC15 | Acceptance/ReleaseBinaryScanTests/Scan_ReleaseProductBinaries_FindsNoFaultHookText (+ Scan_DebugContractsBinary_FindsEveryHookOnlyMarker, Scan_DebugContractsBinary_FindsEveryContractChange56Term); Debug and Release builds | cc56/verify/07-...Release.log (3 of 3), cc56/release-scan-cc56.txt (0 hits in 10 binaries), cc56/verify/01 and 02 (0 warnings) |
| FR-024 | CC56-AC16 | Review of docs/testing.md Fault hooks section (points, modes, parameters, SQL, repeat helper, WSA-08 consumers) | docs/testing.md; summary.md |
| FR-016 (native cases) | CC56-AC1 | Native/FaultPointHookTests: Reach_AllNamesSetToFail_ReturnsInjectedCodeForEach (13 names), Reach_ManagedOnlyModeAtNewPoint_ReturnsZero | cc56/verify/03-... |
Regression rows: Interop.FaultPointsTests 2 of 2, Interop Debug 24 of 24, Interop Release 18 of 18 (cc56/verify/05, 08, 09); feature filter 71 of 71 (cc56/verify/10).

Held back: no mouse- or keyboard-driven row was added or run in this change (operator decision "Skip mouse tests"); the rows listed under "Phase 8 verify and rows held back" stay held back.
Known external failures (not WSA-07): 7 WSA-08 Workshop.Data.Tests Provision_* integration tests ("the creator record could not be written", company_creator_record absent from db/, WSA-06 contract-change #58 open) make the build test Build_IntegrationSwitch_LogsIntegrationCategoryIncludedAndZeroTestsPass fail (cc56/verify/11-build-tests.log).
WSA-08 follow-up (information, not a WSA-07 edit): ProvisionFaultPointsAdapter should call Workshop.Contracts.Testing.FaultPoints.Reach(name, context) and register a Npgsql IFaultEffects fixture; the reserve-barrier call site and the two new Release scan names are WSA-08's. WSA-08 US1-AC6, AC7 and the US2 rows are proved in WSA-08.
Header line "Verified code commit": existing pattern names the last verified code commit; not updated here.

## UI automation evidence ui-20261216-181148

Run on 2026-12-16 at HEAD 47a01cc (contract-change #56) under the desktop UI lock, limited to the tests that post window messages (operator decision "Skip mouse tests"). Debug 12 of 12 passed, Release 4 of 4 passed; no UI changed in #56. Details, filters and the held-back rows: `docs/evidence/WSA-07/ui/ui-20261216-181148/summary.md`. No screenshots are kept (the harness screenshot shows the whole screen).

| Scenario | Test | UI evidence |
| --- | --- | --- |
| US1-AC1 | `SmokeTests/Smoke_OpenHelloAndClose_ApplicationExitsWithCodeZero` | `ui/ui-20261216-181148/Debug/Debug.trx` |
| US1-AC2 to US1-AC6 | `HarnessBehaviourTests` (5 tests) | `ui/ui-20261216-181148/Debug/Debug.trx`, `ui/ui-20261216-181148/Debug/instance-logs/` |
| US2-AC1, AC2, AC3, AC5 (UI), AC8 | `SelfTestFaultTests` (5 tests) | `ui/ui-20261216-181148/Debug/Debug.trx`, `ui/ui-20261216-181148/Debug/instance-logs/` |
| US4-AC1 | `TwoInstancesTests/TwoInstances_FirstClosed_SecondKeepsRunning` | `ui/ui-20261216-181148/Debug/Debug.trx` |
| US2-AC6 | `ReleaseFaultSettingsTests/Release_StartupFaultSettings_AreIgnored` | `ui/ui-20261216-181148/Release/Release.trx`, `ui/ui-20261216-181148/Release/instance-logs/` |
| WSA-03 Release regression | `StartupReleaseTests` (3 tests) | `ui/ui-20261216-181148/Release/Release.trx` |

The mouse-driven rows stay held back (see `summary.md`).

## Review fixes SUP501, SUP502

Support review 2026-12-16 (reviews/support-review-2026-12-16.md), commit 2135978. Evidence folder: docs/evidence/WSA-07/cc56/review-fixes/.

| Finding | Requirement | Scenario | Test | Evidence |
| --- | --- | --- | --- | --- |
| SUP501 (HIGH): ignored WSA_FAULTS entries leave no trace | FR-017 | CC56-AC2 | Core/Testing/FaultPointsTests: Reach_IgnoredEntries_LogOneWarningEachNamingEntryAndReason, Reach_ModeNotAllowedAtPoint_LogLineListsTheAllowedModes, Reach_ValidBlankAndStartupEntries_LogNoIgnoredLine, Reach_IgnoredEntryRepeated_LogsOncePerEntryAndSetting; existing Reach_ModeNotAllowedAtPoint_IsIgnored, Reach_UnknownKeyOrBadValue_IsIgnored, Reach_UnknownOrMalformedSetting_DoesNothing unchanged | review-fixes/00a (RED 3 of 30 failed), review-fixes/01 (30 of 30), 02 (Interop 2 of 2), 03 (native FaultPointHookTests 4 of 4) |
| SUP502 (HIGH): refusal trigger has no database-name guard | FR-022 | CC56-AC12 | Acceptance/CatalogRefusalTests: Install_OnDatabaseOutsideTestNamePattern_RefusesAndInstallsNothing, Install_OnTemporaryCatalog_InstallsTriggerAndFunctionAndRunsAgain; the five earlier install and removal tests unchanged | review-fixes/00b (RED), review-fixes/04 (9 of 9, temporary catalog) |
| SUP502: refused-write message has no removal hint; no removal SQL in the guide | FR-022, FR-024 | CC56-AC16 | Acceptance/CatalogRefusalTests: RefusedWrite_Message_NamesTriggerAndCarriesRemovalHint, DocumentedRemovalSql_AfterInstall_RemovesTriggerAndFunction (runs the sql block of docs/testing.md) | review-fixes/00b (RED), review-fixes/04 (9 of 9) |
| Builds and Release scan after the fixes | FR-024 | CC56-AC15 | ReleaseBinaryScanTests (3 of 3, Release), Debug and Release clean builds | review-fixes/05, 06 (0 warnings), 07 |

Native side left unchanged for SUP501 (managed only); the mouse- and keyboard-driven rows stay held back as before.
