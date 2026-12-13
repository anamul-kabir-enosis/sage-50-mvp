# Traceability: WSA-03 — Startup chain: launcher to bridge to shell, and native to WinForms launch

<!--
Written from .agent/workflow/templates/traceability-template.md.
Issue #4 cites no MVP T-id beyond T10 (the MVP spec trace); the Requirement column holds the FR/SC id of the WSA-03 spec.
Test paths: UI = tests/managed/Workshop.Acceptance/Startup/, UT-M = tests/managed/Workshop.Core.Tests/Interop/, UT-N = tests/native/Workshop.Native.Tests/Interop/.
Evidence files are under docs/evidence/WSA-03/. Pending spec ids US3-AC6, US2-AC10, US2-AC11 and deltas D-1..D-7 exist only in the feature plan.md (not in the signed-off spec).
-->

**Issue**: #4 | **Branch**: `wsa-03-startup-chain-c-launcher` | **Candidate**: the commit that adds this file (polish), refreshed by the verification commit

## Scenarios

| Requirement | Scenario | Test | Evidence |
| --- | --- | --- | --- |
| FR-004 | US1-AC1 | UI `StartupShellTests.Shell_LaunchWithNoCompany_TitleIsNoCompany` | `us1-verify.txt`, `screenshots/cp04-Debug-main-window.png` |
| FR-004 | US1-AC8 | UI `StartupShellTests.Shell_LaunchWithNoCompany_StatusBarShowsNoCompany` | `us1-verify.txt` |
| FR-001 | US1-AC2 | UI `LauncherLogTests.Launcher_Launch_LogsStaBeforeMainWindowShown` | `us1-verify.txt`, `debug-trace.log` |
| FR-003, FR-014 | US1-AC3 | UI `StartupShellTests.Shell_CloseMainWindow_ProcessExitsWithCodeZero` | `us1-verify.txt` |
| FR-014, SC-003 | US1-AC9 | UI `StartupShellTests.Shell_CloseMainWindow_LogsNoFirstChanceExceptions` | `us1-verify.txt` |
| FR-017, FR-002 | US1-AC4 | UI `LauncherFaultTests.Launcher_UnhandledErrorFault_LogsExceptionAndExitsNonZero`; UT-M `FaultPointsTests.Parse_WsaFaultsList_ReturnsNamedPointsAndActions` | `us1-verify.txt` |
| FR-002 | US1-AC5 | UT-M `StartInfoParserTests.Parse_ReservedCompanyArgument_IsAcceptedWithoutEffect`; UI `StartupArgumentsTests.Shell_CompanyArgument_TitleStillNoCompany` | `us1-verify.txt` |
| FR-002 | US1-AC6 | UT-M `StartInfoParserTests.Parse_UnknownArgument_ReportsWarningAndContinues`; UI `StartupArgumentsTests.Launcher_UnknownArgument_LogsWarningAndKeepsRunning` | `us1-verify.txt` |
| FR-017 | US1-AC7 | UI `LauncherFaultTests.Launcher_LogFolderUnavailable_ReportsToDebugOutputAndStarts` | `us1-verify.txt` |
| FR-017, FR-003 | US1-AC10 | UI `LauncherFaultTests.Launcher_ShellStartFailure_ExitsWithShellCode` | `us1-verify.txt` |
| FR-006, FR-008 | US2-AC1 | UI `DiagnosticsHelloTests.Hello_ChooseDiagnosticsHello_OpensModelessOwnedByMainFrame` | `us2-verify.txt`, `screenshots/cp06-cp07-hello-form.png` |
| FR-006 | US2-AC2 | UI `DiagnosticsHelloTests.Hello_PressTab_MovesFocusToNextControl` | `us2-verify.txt` |
| FR-006 | US2-AC8 | UI `DiagnosticsHelloTests.Hello_PressEnter_ActivatesDefaultControl` | `us2-verify.txt` |
| FR-006 | US2-AC9 | UI `DiagnosticsHelloTests.Hello_PressEsc_ClosesFormAndMainWindowStays` | `us2-verify.txt` |
| FR-007, FR-008 | US2-AC3 | UI `DiagnosticsHelloTests.Hello_NativeCallbackControl_ShowsMainFrameOwnedMessageBox` | `us2-verify.txt`, `screenshots/cp10-message-box.png` |
| FR-006, SC-003 | US2-AC4 | UI `DiagnosticsHelloTests.Shell_CloseMainWindowWithHelloOpen_ClosesFormAndExitsZero` | `us2-verify.txt` |
| FR-008 | US2-AC5 | UI (Release) `StartupReleaseTests.Release_InspectMenus_NoDiagnosticsCommand` | `us3-verify.txt` (Release StartupRelease run), `final-verify-release.txt`, `verify/final-verify-release.log` |
| FR-009, SC-005 | US2-AC6 | UI `SelfTestTests.SelfTest_Launch_RoundTripPassesAndExitsZero` (asserts under 5 s) | `us2-verify.txt`, `selftest.log` |
| FR-006 | US2-AC7 | UI `DiagnosticsHelloTests.Hello_ChooseAgain_BringsExistingFormForward` | `us2-verify.txt` |
| FR-006, FR-015 | US2-AC10 (pending spec id, D-2) | UI `DiagnosticsHelloTests.Hello_OpenFailureFault_ShowsErrorBoxLogsAndMainWindowStays` | `us2-verify.txt` |
| FR-006 | US2-AC11 (pending spec id, D-3) | UI `DiagnosticsHelloTests.Hello_ReopenAfterEscClose_OpensNewForm` | `us2-verify.txt` |
| FR-010, FR-015 | US3-AC1 | UI `ErrorBoundaryTests.Boundary_InjectedNativeError_ArrivesInManagedWithCodeAndMessage` | `us3-verify.txt` |
| FR-005, FR-015 | US3-AC2 | UI `ErrorBoundaryTests.Boundary_HelloRaiseError2002_NativeReceivesCodeAndShellStaysRunning` | `us3-verify.txt` |
| FR-005, SC-004 | US3-AC3 | UT-M `ErrorTranslatorTests.RoundTrip_Codes0_1001_2002_KeepCodeAndMessage`; UT-N `InteropResultTests.RoundTrip_Codes0_1001_2002_KeepCodeAndMessage` | `us3-verify.txt` |
| FR-005, FR-015 | US3-AC4 | UI `ErrorBoundaryTests.Boundary_HelloRaiseUnexpected_GenericFailureAndShellStaysRunning` | `us3-verify.txt` |
| FR-005, SC-004 | US3-AC5 | UT-M `ErrorTranslatorTests.RoundTrip_OutOfSetCodesAndUnusualMessages_AreUnchanged`; UT-N `InteropResultTests.RoundTrip_OutOfSetCodesAndUnusualMessages_AreUnchanged`, `BridgeMarshalingTests.WsResultToString_NonAsciiCrLfQuotes1024And1025Chars_RoundTrips` | `us3-verify.txt` |
| FR-015, FR-005 | US3-AC6 (pending spec id, D-1) | UT-N `ErrorGuardTests.GuardCall_CppAndSehEscape_Returns9000WithGenericMessage`; UI `ErrorBoundaryTests.Boundary_InjectedNativeException_ManagedReceivesGenericErrorAndShellStaysRunning`. UT-N `ErrorGuardManagedIncludeTests.GuardCall_FromClrTranslationUnit_CppAndSehLegsReturn9000` (T073) | `us3-verify.txt`, `t073-verify.txt` |
| FR-013, SC-002 | US4-AC1 | UT-M `CheckpointOrderTests.Parse_RecordedDebugLog_CheckpointsCP01ToCP11AscendInDocumentedOrder` | `debug-trace.log`, `debug-trace-notes.md`, `screenshots/cp04-Debug-main-window.png`; call-stack screenshots NOT captured (see Not automated) |
| FR-013, SC-002 | US4-AC2 (narrowed by D-6: CP01-CP04 and CP11 only) | Release build with symbols (build-only) | `release-trace.log`, `release-trace-notes.md`, `screenshots/cp04-Release-main-window.png`; call-stack screenshots NOT captured |
| FR-009, FR-013 | US4-AC3 | Evidence review (copy of the US2-AC6 run log) | `selftest.log` |

## Requirements

| Requirement | Scenario | Test | Evidence |
| --- | --- | --- | --- |
| FR-001 | US1-AC2 | `LauncherLogTests.Launcher_Launch_LogsStaBeforeMainWindowShown` | `us1-verify.txt` |
| FR-002 | US1-AC4..AC6 | `StartInfoParserTests`, `StartupArgumentsTests` (see above) | `us1-verify.txt` |
| FR-003 | US1-AC3, US1-AC10 | `StartupShellTests.Shell_CloseMainWindow_ProcessExitsWithCodeZero`, `LauncherFaultTests.Launcher_ShellStartFailure_ExitsWithShellCode` | `us1-verify.txt` |
| FR-004 | US1-AC1, US1-AC8 | `StartupShellTests` title and status bar tests | `us1-verify.txt` |
| FR-005 | US3-AC2..AC5 | `ErrorTranslatorTests`, `InteropResultTests`, `BridgeMarshalingTests` | `us3-verify.txt` |
| FR-006 | US2-AC1, AC2, AC4, AC7..AC11 | `DiagnosticsHelloTests` | `us2-verify.txt` |
| FR-007 | US2-AC3 | `DiagnosticsHelloTests.Hello_NativeCallbackControl_ShowsMainFrameOwnedMessageBox` | `us2-verify.txt` |
| FR-008 | US2-AC1, US2-AC5 | `DiagnosticsHelloTests` (Debug), `StartupReleaseTests.Release_InspectMenus_NoDiagnosticsCommand` (Release) | `us2-verify.txt`, `us3-verify.txt`, `final-verify-debug.txt`, `final-verify-release.txt` |
| FR-009 | US2-AC6, US4-AC3 | `SelfTestTests.SelfTest_Launch_RoundTripPassesAndExitsZero`; Release absence `StartupReleaseTests.Release_SelfTestArgument_LogsUnknownArgumentWarningAndRunsNoSelfTest` | `us2-verify.txt`, `selftest.log`, `us3-verify.txt` |
| FR-010 | US3-AC1 | `ErrorBoundaryTests.Boundary_InjectedNativeError_ArrivesInManagedWithCodeAndMessage` | `us3-verify.txt` |
| FR-011 | review | Contract headers and `contracts/` reviewed; machine-checkable part is the header-compile and `ErrorTranslatorTests`, `InteropResultTests`, `DiagnosticsIdsCollisionTests` | `us1-verify.txt`, `us3-verify.txt` |
| FR-012 | review | ADR-0001 (`docs/decisions/ADR-0001-hosting-model.md`, tasks T001-T005) | `hosting-proof.txt` |
| FR-013 | US4-AC1, US4-AC2 | `CheckpointOrderTests`; `docs/debugger-guide.md` | `debug-trace.log`, `debug-trace-notes.md`, `release-trace-notes.md` |
| FR-014 | US1-AC3, US1-AC9, US2-AC4 | `StartupShellTests`, `DiagnosticsHelloTests.Shell_CloseMainWindowWithHelloOpen_ClosesFormAndExitsZero` | `us1-verify.txt`, `us2-verify.txt` |
| FR-015 | US3-AC1, AC2, AC4, AC6; US2-AC10 | `ErrorBoundaryTests`, `DiagnosticsHelloTests.Hello_OpenFailureFault_*` | `us2-verify.txt`, `us3-verify.txt` |
| FR-016 | US2-AC1..AC3 | UI tests locate controls through the documented ids (`contracts/automation-ids.md`); automation ids checked by the `DiagnosticsHelloTests` lookups | `us2-verify.txt` |
| FR-017 | US1-AC4, AC7, AC10 | `LauncherFaultTests`; Release absence `StartupReleaseTests.Release_WsaFaultsSet_IsIgnored` | `us1-verify.txt`, `us3-verify.txt` |
| SC-001 | - | Measurement, no pass/fail test: median of 5 Debug launches, 93 ms (target 2000 ms, chosen target D-5) | `sc001-startup-timing.txt`, `reference-machine.txt` |
| SC-002 | US4-AC1, US4-AC2 | `CheckpointOrderTests`; checkpoints reachable per log lines. Call-stack screenshots NOT captured | `debug-trace.log`, `release-trace.log`, notes files |
| SC-003 | US1-AC9, US2-AC4 | `StartupShellTests.Shell_CloseMainWindow_LogsNoFirstChanceExceptions`, `DiagnosticsHelloTests.Shell_CloseMainWindowWithHelloOpen_ClosesFormAndExitsZero` | `us1-verify.txt`, `us2-verify.txt` |
| SC-004 | US3-AC3, US3-AC5 | `ErrorTranslatorTests`, `InteropResultTests` (codes 0, 1001, 2002, 3003) | `us3-verify.txt` |
| SC-005 | US2-AC6 | `SelfTestTests.SelfTest_Launch_RoundTripPassesAndExitsZero` | `us2-verify.txt`, `selftest.log` |

## Not automated

| Requirement | Scenario | Manual evidence |
| --- | --- | --- |
| FR-013, SC-002 | US4-AC1, US4-AC2 call-stack screenshots per checkpoint | NOT captured. No debugger was available to the automated run: only logs and three or four window screenshots exist (`debug-trace-notes.md`). A human must attach Visual Studio per `docs/debugger-guide.md` section 1 and save one stack screenshot per checkpoint to `docs/evidence/WSA-03/screenshots/`. |
| SC-001 | - | Timing measurement (`sc001-startup-timing.txt`); on a developer workstation, not a controlled benchmark machine. |
| FR-011, FR-012 | - | Review of ADR-0001 and the contract headers; `hosting-proof.txt` is a log-based proof. |

## Open items

| Item | State |
| --- | --- |
| T073 `ErrorGuardManagedIncludeTests` (/clr TU, US3-AC6) | Written against the bridge: the native test calls the exported `WsBridge_RunTaskGuarded`, compiled in the /clr `NativeCallbacks.cpp` (`t073-verify.txt`). A /clr file in `Workshop.Native.Tests.dll` itself is not possible (`t073-clr-attempt.txt`, contract-change #33). |
| Pending spec ids US3-AC6, US2-AC10, US2-AC11 and deltas D-1..D-7 | Exist only in `plan.md`; the signed-off spec does not carry them. |
| Ownership | `owned-paths-check.txt`: no violations (operator extended `owned_paths` to the three test folders). Contract changes CC-1..CC-5 (#25-#29) delivered. |

## UI evidence (ui-20261211-211635)

Debug 24 of 24 and Release 3 of 3 UI tests passed under the UI lock. Per scenario: test, result and screenshot are in [summary.md](../evidence/WSA-03/ui/ui-20261211-211635/summary.md). Screenshots: `docs/evidence/WSA-03/ui/ui-20261211-211635/Debug/screenshots/` and `docs/evidence/WSA-03/ui/ui-20261211-211635/Release/screenshots/` (named by test method; for example US1-AC1 `Shell_LaunchWithNoCompany_TitleIsNoCompany.png`, US2-AC1 `Hello_ChooseDiagnosticsHello_OpensModelessOwnedByMainFrame.png`, US2-AC3 `Hello_NativeCallbackControl_ShowsMainFrameOwnedMessageBox.png`, US2-AC5 Release `Release_InspectMenus_NoDiagnosticsCommand.png`). No screenshot for US1-AC3, US1-AC4, US1-AC9, US1-AC10 and Release `Release_WsaFaultsSet_IsIgnored` (reasons in summary.md).

## Final verification

Final batch run on HEAD b0a303e (polish commit): the Debug feature filter under the UI lock passed (UI 24, managed unit 14, native unit 5; 0 failed; 0 build warnings) and the Release build had 0 warnings with `StartupRelease` 3 of 3 passed. Evidence: `final-verify-debug.txt`, `final-verify-release.txt`, `verify/final-verify-debug.log`, `verify/final-verify-release.log`. These runs cover every test row above, so the `us*-verify.txt` evidence for those rows is corroborated by the final logs (`verify/`). T073 stays not run (#33).
