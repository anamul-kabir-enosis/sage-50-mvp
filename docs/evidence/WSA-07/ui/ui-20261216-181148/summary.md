# WSA-07 UI automation evidence ui-20261216-181148

Phase release.ui_automation, 2026-12-16 (UTC 18:11 to 18:14), worktree HEAD 47a01cc (contract-change #56, never pushed). Gate tech_lead_review: merge_ready_with_gaps at 47a01cc. Contract-change #56 added only test-hook code, native name list entries and tests; no UI changed. The point of this run is that the window-message UI rows still pass at that HEAD.

Overall: Debug pass (12 of 12), Release pass (4 of 4). No failed test.

## How it ran

- Fixtures: `pwsh -File tools/reset-fixtures.ps1` with `feature-env.ps1` sourced, against the feature catalog `wsa_catalog_wsa07`: the catalog database does not exist, so nothing was removed (`reset-fixtures.log`). No other database was touched.
- Each configuration was built with `build/build.ps1` (0 warnings, 0 errors) and then tested with vstest through `Invoke-VstestRun` of `build/BuildCommon.ps1` with `/logger:trx` on `out\<Config>\Workshop.Acceptance.dll`, because `build.ps1 -Test` writes no TRX file. The filters are the ones of `build.ps1 -Test -Integration`, narrowed by class name (the same as run ui-20261215-092447).
- Both runs held the machine-wide desktop UI lock (`Invoke-UiLock.ps1 -Owner WSA-07`) and minimized all windows first (`Shell.Application.MinimizeAll()`, under the lock). Only tests that post window messages ran.
- Debug filter: `(TestCategory=Smoke&FullyQualifiedName~SmokeTests)|(TestCategory=UI&(FullyQualifiedName~HarnessBehaviourTests|FullyQualifiedName~TwoInstancesTests|FullyQualifiedName~SelfTestFaultTests|FullyQualifiedName~ReleaseFaultSettingsTests))` (12 tests; ReleaseFaultSettingsTests has no Debug test).
- Release filter: `TestCategory=UI&(FullyQualifiedName~ReleaseFaultSettingsTests|FullyQualifiedName~StartupReleaseTests)` (4 tests).

## Screenshots

No screenshots are kept. The harness screenshot captures the whole screen, including other programs, so none was copied into `docs/evidence`. Evidence is the TRX files, the console logs, the instance logs and this file. In the TRX files, console logs and instance logs, the user and machine names are replaced by `USER` and `MACHINE` (no other change).

## Debug (`Debug/Debug.trx`, `Debug/run.log`, `Debug/instance-logs/`: 14 launcher logs)

| Scenario | Test | Result | Screenshot |
| --- | --- | --- | --- |
| US1-AC1 | Smoke.SmokeTests.Smoke_OpenHelloAndClose_ApplicationExitsWithCodeZero | Passed | none kept |
| US1-AC2 | HarnessBehaviourTests.MainWindow_NoCompanyOpen_ReportsTitleAndSessionState | Passed | none kept |
| US1-AC3 | HarnessBehaviourTests.HelloDiagnostic_NativeCallbackTriggered_ConfirmationIsFoundAndAcknowledged | Passed | none kept |
| US1-AC4 | HarnessBehaviourTests.FailedCheck_HelloDoesNotOpen_KeepsScreenshotAndLog | Passed | none kept (the test saves a failure screenshot by design; not copied) |
| US1-AC5 | HarnessBehaviourTests.CheckEnd_InstanceDoesNotClose_EndsOnlyItsOwnInstanceAndFails | Passed | none kept |
| US1-AC6 | HarnessBehaviourTests.MainWindowWait_NoWindowAppears_FailsCheckWithEvidence | Passed | none kept |
| US2-AC1 | SelfTestFaultTests.SelfTest_FaultSetToFail_ExitsTwelveAndLogsBothSides | Passed | none kept |
| US2-AC2 | SelfTestFaultTests.SelfTest_FaultSetToDelay_HoldsEachSideThenPasses | Passed | none kept |
| US2-AC3 | SelfTestFaultTests.SelfTest_BlockedPointReleased_LeavesAfterSignalAndPasses | Passed | none kept |
| US2-AC5 (UI) | SelfTestFaultTests.SelfTest_UnknownOrMalformedFaults_Passes | Passed | none kept |
| US2-AC8 | SelfTestFaultTests.SelfTest_BlockOutlastsWatchdog_ExitsTwelveWithoutInjectedCode | Passed | none kept |
| US4-AC1 | TwoInstancesTests.TwoInstances_FirstClosed_SecondKeepsRunning | Passed | none kept |

## Release (`Release/Release.trx`, `Release/run.log`, `Release/instance-logs/`: 4 launcher logs)

| Scenario | Test | Result | Screenshot |
| --- | --- | --- | --- |
| US2-AC6 | ReleaseFaultSettingsTests.Release_StartupFaultSettings_AreIgnored | Passed | none kept |
| WSA-03 Release regression (no WSA-07 scenario id) | StartupReleaseTests.Release_WsaFaultsSet_IsIgnored | Passed | none kept |
| WSA-03 Release regression | StartupReleaseTests.Release_InspectMenus_NoDiagnosticsCommand | Passed | none kept |
| WSA-03 Release regression | StartupReleaseTests.Release_SelfTestArgument_LogsUnknownArgumentWarningAndRunsNoSelfTest | Passed | none kept |

## Held back by operator decision ("Skip mouse tests", 2026-12-15)

These rows drive the desktop with mouse or keyboard input and were not run, and no filter that matches them was used (`~Release` also matches the out\Release path):

| Row | Not run |
| --- | --- |
| Debug Startup regression | 24 tests in `Startup/` (DiagnosticsHelloTests, ErrorBoundaryTests, LauncherFaultTests, LauncherLogTests, SelfTestTests, StartupArgumentsTests, StartupShellTests); T036 and the matching T050 rows stay open |
| Debug Shell regression | 2 tests, `Shell/ShellMenuTests` |
| Release row, full filter | 3 tests, `Com/SessionStatusReleaseTests` (WSA-04), plus the Startup/ and Shell/ tests the filter `~Release` also matches |
| Not a plan row | `Com/SessionStatusTests` (13 tests, WSA-04) |
| acceptance-full | `tools/run-acceptance.ps1` is absent and not owned by this ticket (TLD003) |
