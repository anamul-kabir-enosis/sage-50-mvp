# WSA-04 UI automation evidence: ui-20261214-094519

HEAD `56bbb60`. Both runs went through `Invoke-UiLock.ps1 -Owner WSA-04`.

| Config | Built and run from | Filter | Result |
| --- | --- | --- | --- |
| Debug | `.worktrees/wsa-04-com-session-status-service` | `TestCategory=UI&(FullyQualifiedName~Workshop.Acceptance.Com\|FullyQualifiedName~ShellMenuTests)&FullyQualifiedName!~SessionStatusReleaseTests` | 15 passed, 0 failed |
| Release | temporary detached worktree `.worktrees/wsa-04-ui-release` (removed afterwards) | `TestCategory=UI&FullyQualifiedName~SessionStatusReleaseTests` | 3 passed, 0 failed |

## Notes
- Release used a temporary tree because a `Workshop.Launcher.exe` not started by this run locked the feature worktree's `out/Release`. It was not stopped.
- `SessionStatusTests` and `ShellMenuTests` start `out/Debug`; `SessionStatusReleaseTests` start `out/Release`. The filters follow that split.
- Fixture reset skipped: `tools/reset-fixtures.ps1` (WSA-07) is not merged and the ticket uses no database.
- Screenshots: none. The WSA-03 harness takes none and no capture was added.
- `build.ps1 -Test` writes no TRX, so each run built with `build/build.ps1 -Configuration <Config>` and then ran `Workshop.Acceptance.dll` through `Invoke-VstestRun` (`build/BuildCommon.ps1`) with a results directory. The Debug build was incremental.
- TRX files were renamed to `WSA-04-<Config>.trx`, so `console.log` shows the original names.
- App logs are matched to tests by run order and log content. `ShellMenuTests` (rundll32 host) has no launcher log. A log without an exit line is from a process the test ended after its assertions.

## Debug
Files: `Debug/WSA-04-Debug.trx`, `Debug/build.log`, `Debug/console.log`. Logs are `Debug/app-logs/launcher-20261214-<id>.log`.

| Scenario | Test | Result | Screenshot | Log id |
| --- | --- | --- | --- | --- |
| US1-AC1 | SessionStatusTests.SessionStatus_NoCompanyOpen_ShowsNoCompany | passed | none | 095236-19324 |
| US1-AC2 | SessionStatusTests.SessionStatus_ServiceNotRegistered_ReportsNotAvailableAndKeepsRunning | passed | none | 095240-6224 |
| US1-AC3 | SessionStatusTests.SessionStatus_OtherInstanceExited_StillShowsNoCompany | passed | none | 095238-8436, 095238-8316 |
| US2-AC3 | SessionStatusTests.ComSelfTest_ShippedSource_CompanyListIsNotImplemented | passed | none | 095226-14156 |
| US3-AC1 | SessionStatusTests.Exit_AfterTenStatusChecks_LogsRevokedWithNoInstances | passed | none | 095227-5252 |
| US3-AC2 | SessionStatusTests.ComSelfTest_AfterRevocation_ActivationReportsClassNotRegistered | passed | none | 095222-5036 |
| US3-AC3 | SessionStatusTests.ShellStartFailure_InjectedFault_RevokesAndExitsWithShellCode | passed | none | 095242-5068 |
| US3-AC4 | SessionStatusTests.ComSelfTest_DebugBuild_CallsFourOperationsAndExitsZero | passed | none | 095223-19144 |
| US3-AC5 | SessionStatusTests.ComSelfTest_ServiceNotRegistered_ExitsWithSelfTestFailureCode | passed | none | 095225-1256 |
| US3-AC6 | manual (operator) | not run (operator) | none | - |
| US3-AC7 | SessionStatusTests.ComOption_WithoutSelfTest_StartsNormallyAndWarns | passed | none | 095221-11624 |
| US3-AC8 | SessionStatusTests.Exit_ServiceNotRegistered_LogsNoRevocationClaim | passed | none | 095232-18468 |
| US4-AC1 | SessionStatusTests.SessionCounters_TwoStatusChecks_LogsTwoActivationsAndTwoReleases | passed | none | 095233-13712 |
| US4-AC2 | manual debugger trace (operator) | not run (operator) | none | - |
| FR-018 | SessionStatusTests.ComSelfTest_ProbeSource_ValuesCrossTheComBoundary | passed | none | 095224-5296 |
| US5-AC1 (WSA-02) | ShellMenuTests.ShellMenu_TopLevelMenusOpened_ListEveryMvpCommand | passed | none | - |
| US5-AC2 (WSA-02, changed) | ShellMenuTests.ShellMenu_SessionNotReady_DisablesEveryCommandExceptExitAndSessionStatus | passed | none | - |

## Release
Files: `Release/WSA-04-Release.trx`, `Release/build.log`, `Release/console.log`. Logs are `Release/app-logs/launcher-20261214-<id>.log`.

| Scenario | Test | Result | Screenshot | Log id |
| --- | --- | --- | --- | --- |
| US3-AC9 | SessionStatusReleaseTests.Release_ExitAfterStatusCheck_LogsRevokedWithNoInstances | passed | none | 095409-12444 |
| US4-AC3 | SessionStatusReleaseTests.Release_NoComRegisterArgument_IsIgnoredAndStatusShowsNoCompany | passed | none | 095411-6912 |
| US4-AC4 | SessionStatusReleaseTests.Release_InspectMenus_NoCounterDumpCommand | passed | none | 095410-6020 |

US1-AC4, US2-AC1, US2-AC2 and US2-AC4 to US2-AC8 are unit tests, outside this run.
