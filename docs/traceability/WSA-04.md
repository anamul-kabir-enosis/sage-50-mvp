# Traceability: WSA-04 — COM session-status service with application-lifetime class factory

<!--
Written from .agent/workflow/templates/traceability-template.md.
Issue #5 cites MVP spec T10 and CO-05; the Requirement column holds that id where the row traces it, with the FR/SC id of the WSA-04 spec.
Test paths: UI = tests/managed/Workshop.Acceptance/Com/SessionStatusTests.cs (Shell/ShellMenuTests.cs for US5-AC2),
UT-M = tests/managed/Workshop.Core.Tests/ComServices/, UT-N = tests/native/Workshop.Native.Tests/Shell/.
Evidence files are under docs/evidence/WSA-04/.
Automated rows name final-verify.md (task T068, run on HEAD dd44564) and the result log under verify/: every test named in
the two tables passed in the feature filter and in both regression runs. Two build guard tests are red (final-verify.md);
they are not tests of a row here.
The refine changes after dd44564 were verified again: refine-verify.md.
-->

**Issue**: #5 | **Branch**: `wsa-04-com-session-status-service` | **Candidate**: `dd44564` (verified); this file is updated in the commit that adds the evidence

## Scenarios

| Requirement | Scenario | Test | Evidence |
| --- | --- | --- | --- |
| T10; FR-001, FR-004, FR-005, SC-001 | US1-AC1 | UI `SessionStatusTests.SessionStatus_NoCompanyOpen_ShowsNoCompany` | `final-verify.md`, `verify/feature-filter.log`, `ui/ui-20261214-094519/Debug/WSA-04-Debug.trx` |
| FR-006, FR-010, FR-017 | US1-AC2 | UI `SessionStatusTests.SessionStatus_ServiceNotRegistered_ReportsNotAvailableAndKeepsRunning`; UT-N `SessionStatusCommandTests.OnSessionStatus_ClassNotRegistered_ShowsNotAvailableWithRestartAdvice`, `OnSessionStatus_OtherActivationFailure_ShowsNotAvailableWithCodeOnly` | `final-verify.md`, `verify/feature-filter.log`, `ui/ui-20261214-094519/Debug/WSA-04-Debug.trx` |
| FR-009 | US1-AC3 | UI `SessionStatusTests.SessionStatus_OtherInstanceExited_StillShowsNoCompany` | `final-verify.md`, `verify/feature-filter.log`, `ui/ui-20261214-094519/Debug/WSA-04-Debug.trx` |
| FR-017 | US1-AC4 | UT-M `SessionStatusHostTests.Start_RegistrationThrows_LogsHResultAndReturns` | `final-verify.md`, `verify/feature-filter.log` |
| FR-002, FR-003, FR-005 | US2-AC1 | UT-M `SessionStatusServiceTests.GetActiveCompany_ReadySource_ReturnsStateCompanyAndToken`; UT-N `SessionStatusCommandTests.OnSessionStatus_ReadyWithCompany_ShowsStateCompanyAndToken` | `final-verify.md`, `verify/feature-filter.log` |
| FR-003, FR-005 | US2-AC2 | UT-M `SessionStatusServiceTests.GetState_TransitionalStateWithoutCompany_ReturnsStateAndEmptyValues` (Opening, Closing); UT-N `SessionStatusCommandTests.OnSessionStatus_TransitionalStateWithoutCompany_ShowsStateNameOnly` | `final-verify.md`, `verify/feature-filter.log` |
| FR-002 | US2-AC3 | UI `SessionStatusTests.ComSelfTest_ShippedSource_CompanyListIsNotImplemented` | `final-verify.md`, `verify/feature-filter.log`, `ui/ui-20261214-094519/Debug/WSA-04-Debug.trx` |
| FR-002 | US2-AC4 | UT-M `SessionStatusServiceTests.GetState_SourceFails_ThrowsSourceHResult` | `final-verify.md`, `verify/feature-filter.log` |
| FR-006 | US2-AC5 | UT-N `SessionStatusCommandTests.OnSessionStatus_AnyCallFails_ShowsOnlyReadErrorWithCode` | `final-verify.md`, `verify/feature-filter.log` |
| FR-002, FR-005 | US2-AC6 | UT-M `SessionStatusServiceTests.GetActiveCompany_ClosingSourceWithCompany_ReturnsStateCompanyAndToken`; UT-N `SessionStatusCommandTests.OnSessionStatus_ClosingWithCompany_ShowsStateCompanyAndToken` | `final-verify.md`, `verify/feature-filter.log` |
| FR-002 | US2-AC7 | UT-M `SessionStatusServiceTests.ListCompanies_SourceHasCodes_ReturnsCodes` | `final-verify.md`, `verify/feature-filter.log` |
| FR-002 | US2-AC8 | UT-M `SessionStatusServiceTests.ListCompanies_SourceListIsEmpty_ReturnsNoCodes` | `final-verify.md`, `verify/feature-filter.log` |
| T10, CO-05; FR-007, FR-008, FR-012, SC-002 | US3-AC1 | UI `SessionStatusTests.Exit_AfterTenStatusChecks_LogsRevokedWithNoInstances` | `final-verify.md`, `verify/feature-filter.log`, `exit-log.txt`, `ui/ui-20261214-094519/Debug/WSA-04-Debug.trx` |
| T10; FR-008, FR-013 | US3-AC2 | UI `SessionStatusTests.ComSelfTest_AfterRevocation_ActivationReportsClassNotRegistered` | `final-verify.md`, `verify/feature-filter.log`, `selftest-log.txt`, `ui/ui-20261214-094519/Debug/WSA-04-Debug.trx` |
| CO-05; FR-008 | US3-AC3 | UI `SessionStatusTests.ShellStartFailure_InjectedFault_RevokesAndExitsWithShellCode` | `final-verify.md`, `verify/feature-filter.log`, `ui/ui-20261214-094519/Debug/WSA-04-Debug.trx` |
| T10; FR-013 | US3-AC4 | UI `SessionStatusTests.ComSelfTest_DebugBuild_CallsFourOperationsAndExitsZero` | `final-verify.md`, `verify/feature-filter.log`, `selftest-log.txt`, `activation-proof.txt` (activation line only), `ui/ui-20261214-094519/Debug/WSA-04-Debug.trx` |
| FR-013 | US3-AC5 | UI `SessionStatusTests.ComSelfTest_ServiceNotRegistered_ExitsWithSelfTestFailureCode` | `final-verify.md`, `verify/feature-filter.log`, `ui/ui-20261214-094519/Debug/WSA-04-Debug.trx` |
| FR-013 | US3-AC7 | UI `SessionStatusTests.ComOption_WithoutSelfTest_StartsNormallyAndWarns` | `final-verify.md`, `verify/feature-filter.log`, `ui/ui-20261214-094519/Debug/WSA-04-Debug.trx` |
| FR-010, FR-012 | US3-AC8 | UI `SessionStatusTests.Exit_ServiceNotRegistered_LogsNoRevocationClaim` | `final-verify.md`, `verify/feature-filter.log`, `ui/ui-20261214-094519/Debug/WSA-04-Debug.trx` |
| FR-012 | US3-AC9 | UI (Release) `SessionStatusReleaseTests.Release_ExitAfterStatusCheck_LogsRevokedWithNoInstances` | `final-verify.md`, `verify/feature-filter.log`, `ui/ui-20261214-094519/Release/WSA-04-Release.trx` |
| FR-011 | US4-AC1 | UI `SessionStatusTests.SessionCounters_TwoStatusChecks_LogsTwoActivationsAndTwoReleases` | `final-verify.md`, `verify/feature-filter.log`, `ui/ui-20261214-094519/Debug/WSA-04-Debug.trx` |
| FR-010 | US4-AC3 | UI (Release) `SessionStatusReleaseTests.Release_NoComRegisterArgument_IsIgnoredAndStatusShowsNoCompany` | `final-verify.md`, `verify/feature-filter.log`, `ui/ui-20261214-094519/Release/WSA-04-Release.trx` |
| FR-011 | US4-AC4 | UI (Release) `SessionStatusReleaseTests.Release_InspectMenus_NoCounterDumpCommand` | `final-verify.md`, `verify/feature-filter.log`, `ui/ui-20261214-094519/Release/WSA-04-Release.trx` |
| FR-005 | US5-AC2 (WSA-02, changed) | UI `ShellMenuTests.ShellMenu_SessionNotReady_DisablesEveryCommandExceptExitAndSessionStatus` | `final-verify.md`, `verify/feature-filter.log`, `ui/ui-20261214-094519/Debug/WSA-04-Debug.trx` |
| FR-005 | US5-AC3 (WSA-02, changed) | UT-N `StubCommandTests` (the status entry is removed) | `final-verify.md`, `verify/feature-filter.log` |

## Requirements

| Requirement | Scenario | Test | Evidence |
| --- | --- | --- | --- |
| FR-001 | US1-AC1 | `SessionStatusTests.SessionStatus_NoCompanyOpen_ShowsNoCompany` | `final-verify.md`, `verify/feature-filter.log` |
| FR-002, FR-004 | US2-AC3 | UT-M `SessionStatusServiceTests.ListCompanies_SourceHasNoList_ThrowsNotImplemented`; UI `SessionStatusTests.ComSelfTest_ShippedSource_CompanyListIsNotImplemented` | `final-verify.md`, `verify/feature-filter.log` |
| FR-003 | US1-AC1, US2-AC2 | UT-M `SessionStatusServiceTests.SessionState_Values_AreTheContractValues` | `final-verify.md`, `verify/feature-filter.log` |
| FR-005 | Supporting | UT-N `SessionStatusCommandTests.OnSessionStatus_UnknownState_ShowsNumber` | `final-verify.md`, `verify/feature-filter.log` |
| FR-007, FR-009 | US1-AC1 | `SessionStatusTests.SessionStatus_NoCompanyOpen_ShowsNoCompany` (registration in the launcher, activation from native code) | `final-verify.md`, `verify/feature-filter.log`, `activation-proof.txt` |
| FR-008, FR-012 | Supporting | UT-M `SessionStatusHostTests.Stop_CallerHoldsInstance_WarnsAndReturnsFalse`, `Stop_RevocationThrows_LogsHResultAndReturnsFalse`. They prove the `false` result of `Stop`. No test covers the mapping of that result to exit code 12 under `--com`; see Not automated | `final-verify.md`, `verify/feature-filter.log` |
| FR-011 | Supporting | UT-M `SessionStatusCountersTests.Write_CallerHoldsInstance_CountsItAsLive`, `Add_EarlierInstanceReleased_DropsItBeforeTheNextCount` | `final-verify.md`, `verify/feature-filter.log`; second test: `refine-verify.md` |
| FR-014, SC-007 | Supporting | Review of `docs/provenance.md` (rows with ticket WSA-04) | See Not automated |
| FR-015 | Supporting | Review of `docs/decisions/ADR-0003-com-service.md` and debugger guide section 2 | `section1-lines.txt` (section 2 line references) |
| FR-016, SC-006 | Supporting | Debug and Release `x86` build with `build/build.ps1` | `final-verify.md`, `verify/build-debug.log`, `verify/build-release.log` |
| FR-018 | Supporting | UT-M `ComContractTests.ManagedDeclarations_ComparedWithIdl_Match`; UI `SessionStatusTests.ComSelfTest_ProbeSource_ValuesCrossTheComBoundary` (probe check across the COM boundary) | `final-verify.md`, `verify/feature-filter.log` |

## Not automated

| Requirement | Scenario | Manual evidence |
| --- | --- | --- |
| FR-009, SC-004 | US3-AC6 | Not run (manual, operator). Procedure and empty result table: `us3-ac6-standard-account.md`. No reviewer or date yet. UI run `ui-20261214-094519`: not run (operator) |
| T10; FR-015, SC-005 | US4-AC2 | Not run (manual, operator). Procedure and empty result table: `us4-ac2-debugger-trace.md`. No reviewer or date yet. UI run `ui-20261214-094519`: not run (operator) |
| SC-003 | Call-stack screenshot, self-test log and exit log | Self-test log and exit log from automated runs: `selftest-log.txt`, `exit-log.txt`. The call-stack screenshot is not taken (manual, operator, task T065) |
| FR-012 (plan D2) | Exit code 12 when `Stop` returns false under `--com` | Code review of `src/managed/Workshop.Launcher/ComHost.cs`, 2026-12-14, by the implementing agent: line 49 keeps the result of `Stop`; line 55 requires it for `com selftest passed`; lines 63 to 65 return `ExitCodes.SelfTestFailure` (12) when it is false, whatever the shell's code is. Release ignores the result |
| FR-014, SC-007 | Provenance of the three COM identifiers | Comparison of `WorkshopSession.idl` with `docs/provenance.md`, 2026-12-14, by the implementing agent: the IID, LIBID and CLSID are listed |
| Debugger guide section 1 | CP02 and CP03 call stacks with `ComHost.Run` | Line references printed in `section1-lines.txt`; the call stacks are read from code and not observed in a debugger |
