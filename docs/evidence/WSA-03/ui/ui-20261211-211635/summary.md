# WSA-03 UI automation evidence: ui-20261211-211635

Worktree HEAD cb7f421. Both runs went through `.agent/workflow/scripts/Invoke-UiLock.ps1 -Owner WSA-03`. Console output (UTC-stamped per line) is in `Debug/console.log` and `Release/console.log`.

| Config | Command filter | Result |
| --- | --- | --- |
| Debug | `TestCategory=UI&FullyQualifiedName~Startup&FullyQualifiedName!~StartupRelease` (both x86 debug redist folders on PATH) | 24 passed, 0 failed |
| Release | `TestCategory=UI&FullyQualifiedName~StartupRelease` | 3 passed, 0 failed |

## Notes (honest limits)
- Database: this ticket touches none. The fixture reset (`tools/reset-fixtures.ps1`) and catalog DB steps were skipped; `feature-env.ps1` was not needed.
- TRX: `build/build.ps1` does not pass a results directory to vstest, so no TRX file exists. The console logs are the result record.
- The WSA-03 harness (`LauncherSession`) takes no screenshots. Screenshots come from an external capture script run during the tests (a poller on `Workshop.Launcher.exe` processes, PrintWindow of each visible top-level window of that process, composed and cropped to the launcher's windows). It is not part of the repo.
- The screenshot is the last poll (about 120 ms interval) in which a window of that process was visible, normally just before the test closed the launcher. It is the last visible state, not a post-assertion state; it does not prove the assertion.
- Test to screenshot mapping is by order: tests ran serially, one launcher process each, NUnit order (fixture then method, alphabetical), 24 processes for 24 tests (3 for 3 in Release). Cross-checks: `--diagnostics-selftest`, `--bogus`, `--company ALDER` command lines and the Hello/Error windows in the right rows. Per-process data: `Debug/screenshots/capture-index.csv`, `Release/screenshots/capture-index.csv` (rows are in process start order).
- Tests with no screenshot: 5 (Debug: ShellStartFailure and UnhandledErrorFault, where the launcher exits without a window by design; Shell_CloseMainWindow_LogsNoFirstChanceExceptions and Shell_CloseMainWindow_ProcessExitsWithCodeZero, whose launcher lived about 0.6 s and was not seen with a window by the poll; Release: Release_WsaFaultsSet_IsIgnored, same reason). Nothing was fabricated.
- An earlier attempt of the Debug run was discarded because the capture script failed to compile (no screenshots); the evidence here is from the rerun. Only processes started by the tests were involved; no process was killed by this phase.
- Release screenshot confirms the menu bar has Company, Maintain, Tasks, Lists (no Diagnostics); Debug screenshots show Diagnostics.

## Debug

| Scenario | Test | Result | Screenshot | Windows captured |
| --- | --- | --- | --- | --- |
| US2-AC7 | DiagnosticsHelloTests.Hello_ChooseAgain_BringsExistingFormForward | passed | Debug/screenshots/Hello_ChooseAgain_BringsExistingFormForward.png | Hello | Workshop Accounting - No company |
| US2-AC1 | DiagnosticsHelloTests.Hello_ChooseDiagnosticsHello_OpensModelessOwnedByMainFrame | passed | Debug/screenshots/Hello_ChooseDiagnosticsHello_OpensModelessOwnedByMainFrame.png | Hello | Workshop Accounting - No company |
| US2-AC3 | DiagnosticsHelloTests.Hello_NativeCallbackControl_ShowsMainFrameOwnedMessageBox | passed | Debug/screenshots/Hello_NativeCallbackControl_ShowsMainFrameOwnedMessageBox.png | Workshop Accounting | Hello | Workshop Accounting - No company |
| US2-AC10 | DiagnosticsHelloTests.Hello_OpenFailureFault_ShowsErrorBoxLogsAndMainWindowStays | passed | Debug/screenshots/Hello_OpenFailureFault_ShowsErrorBoxLogsAndMainWindowStays.png | Workshop Accounting - No company |
| US2-AC8 | DiagnosticsHelloTests.Hello_PressEnter_ActivatesDefaultControl | passed | Debug/screenshots/Hello_PressEnter_ActivatesDefaultControl.png | Hello | Workshop Accounting - No company |
| US2-AC9 | DiagnosticsHelloTests.Hello_PressEsc_ClosesFormAndMainWindowStays | passed | Debug/screenshots/Hello_PressEsc_ClosesFormAndMainWindowStays.png | Workshop Accounting - No company |
| US2-AC2 | DiagnosticsHelloTests.Hello_PressTab_MovesFocusToNextControl | passed | Debug/screenshots/Hello_PressTab_MovesFocusToNextControl.png | Hello | Workshop Accounting - No company |
| US2-AC11 | DiagnosticsHelloTests.Hello_ReopenAfterEscClose_OpensNewForm | passed | Debug/screenshots/Hello_ReopenAfterEscClose_OpensNewForm.png | Hello | Workshop Accounting - No company |
| US2-AC4 | DiagnosticsHelloTests.Shell_CloseMainWindowWithHelloOpen_ClosesFormAndExitsZero | passed | Debug/screenshots/Shell_CloseMainWindowWithHelloOpen_ClosesFormAndExitsZero.png | Hello | Workshop Accounting - No company |
| US3-AC2 | ErrorBoundaryTests.Boundary_HelloRaiseError2002_NativeReceivesCodeAndShellStaysRunning | passed | Debug/screenshots/Boundary_HelloRaiseError2002_NativeReceivesCodeAndShellStaysRunning.png | Workshop Accounting - Error | Hello | Workshop Accounting - No company |
| US3-AC4 | ErrorBoundaryTests.Boundary_HelloRaiseUnexpected_GenericFailureAndShellStaysRunning | passed | Debug/screenshots/Boundary_HelloRaiseUnexpected_GenericFailureAndShellStaysRunning.png | Workshop Accounting - Error | Hello | Workshop Accounting - No company |
| US3-AC1 | ErrorBoundaryTests.Boundary_InjectedNativeError_ArrivesInManagedWithCodeAndMessage | passed | Debug/screenshots/Boundary_InjectedNativeError_ArrivesInManagedWithCodeAndMessage.png | Workshop Accounting - No company |
| US3-AC6 | ErrorBoundaryTests.Boundary_InjectedNativeException_ManagedReceivesGenericErrorAndShellStaysRunning | passed | Debug/screenshots/Boundary_InjectedNativeException_ManagedReceivesGenericErrorAndShellStaysRunning.png | Workshop Accounting - No company |
| US1-AC7 | LauncherFaultTests.Launcher_LogFolderUnavailable_ReportsToDebugOutputAndStarts | passed | Debug/screenshots/Launcher_LogFolderUnavailable_ReportsToDebugOutputAndStarts.png | Workshop Accounting - No company |
| US1-AC10 | LauncherFaultTests.Launcher_ShellStartFailure_ExitsWithShellCode | passed | none (launcher exited, or its window was not seen by the capture poll) | - |
| US1-AC4 | LauncherFaultTests.Launcher_UnhandledErrorFault_LogsExceptionAndExitsNonZero | passed | none (launcher exited, or its window was not seen by the capture poll) | - |
| US1-AC2 | LauncherLogTests.Launcher_Launch_LogsStaBeforeMainWindowShown | passed | Debug/screenshots/Launcher_Launch_LogsStaBeforeMainWindowShown.png | Workshop Accounting - No company |
| US2-AC6 | SelfTestTests.SelfTest_Launch_RoundTripPassesAndExitsZero | passed | Debug/screenshots/SelfTest_Launch_RoundTripPassesAndExitsZero.png | Workshop Accounting - No company |
| US1-AC6 | StartupArgumentsTests.Launcher_UnknownArgument_LogsWarningAndKeepsRunning | passed | Debug/screenshots/Launcher_UnknownArgument_LogsWarningAndKeepsRunning.png | Workshop Accounting - No company |
| US1-AC5 | StartupArgumentsTests.Shell_CompanyArgument_TitleStillNoCompany | passed | Debug/screenshots/Shell_CompanyArgument_TitleStillNoCompany.png | Workshop Accounting - No company |
| US1-AC9 | StartupShellTests.Shell_CloseMainWindow_LogsNoFirstChanceExceptions | passed | none (launcher exited, or its window was not seen by the capture poll) | - |
| US1-AC3 | StartupShellTests.Shell_CloseMainWindow_ProcessExitsWithCodeZero | passed | none (launcher exited, or its window was not seen by the capture poll) | - |
| US1-AC8 | StartupShellTests.Shell_LaunchWithNoCompany_StatusBarShowsNoCompany | passed | Debug/screenshots/Shell_LaunchWithNoCompany_StatusBarShowsNoCompany.png | Workshop Accounting - No company |
| US1-AC1 | StartupShellTests.Shell_LaunchWithNoCompany_TitleIsNoCompany | passed | Debug/screenshots/Shell_LaunchWithNoCompany_TitleIsNoCompany.png | Workshop Accounting - No company |

## Release

| Scenario | Test | Result | Screenshot | Windows captured |
| --- | --- | --- | --- | --- |
| US2-AC5 | StartupReleaseTests.Release_InspectMenus_NoDiagnosticsCommand | passed | Release/screenshots/Release_InspectMenus_NoDiagnosticsCommand.png | Workshop Accounting - No company |
| FR-009 (Release absence) | StartupReleaseTests.Release_SelfTestArgument_LogsUnknownArgumentWarningAndRunsNoSelfTest | passed | Release/screenshots/Release_SelfTestArgument_LogsUnknownArgumentWarningAndRunsNoSelfTest.png | Workshop Accounting - No company |
| FR-017 (Release absence) | StartupReleaseTests.Release_WsaFaultsSet_IsIgnored | passed | none (launcher exited, or its window was not seen by the capture poll) | - |

