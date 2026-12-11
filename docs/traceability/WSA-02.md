# Traceability: WSA-02 — Multi-project x86 solution skeleton, MSBuild configurations and CI

<!--
Written from .agent/workflow/templates/traceability-template.md.
Issue #3 cites no CO-/MD-/IN-/AC-/T id, so the Requirement column holds the FR/SC id of the WSA-02 spec.
Pester tests are named by test name (tags are not exported); native tests are TAEF-style methods with a Scenario attribute.
Evidence files are under docs/evidence/WSA-02/.
-->

**Issue**: #3 | **Branch**: `wsa-02-multi-project-x86-solution` | **Candidate**: the commit that adds this file (see `final-verify.md`)

| Requirement | Scenario | Test | Evidence |
| --- | --- | --- | --- |
| FR-001, FR-003, FR-006 | US1-AC1 | `build/tests/BuildOutputs.Tests.ps1` `Build_DebugClean_ProducesLauncherAndEveryProjectBinaryWithNoManagedWarnings` | `final-build-debug.txt`, `final-pester-full.txt` |
| FR-001, FR-006 | US1-AC2 | `build/tests/BuildOutputs.Tests.ps1` `Build_ReleaseClean_ProducesLauncherAndEveryProjectBinary` | `final-build-release.txt`, `final-pester-full.txt` |
| FR-001 | US1-AC1 (structure) | `build/tests/Solution.Tests.ps1` `Solution_Loaded_ContainsExactly16ProjectsWithTheContractReferences` | `final-pester-full.txt` |
| FR-003 | US1-AC1 (toolset) | `build/tests/Solution.Tests.ps1` `Projects_Inspected_UseV142Net48AndMsBuildOnly` | `final-pester-full.txt` |
| SC-007, FR-001 | Guard | `build/tests/Solution.Tests.ps1` `Projects_Inspected_SourcesAreWildcardItemsAndIdHeadersAndReferencesUnchanged` | `us6-guard-red.txt` (RED), `final-pester-full.txt` (GREEN) |
| FR-004 | US1-AC1 | `build/tests/BuildOutputs.Tests.ps1` `Build_Completed_WritesEveryBinaryAndLibToOutConfiguration` | `final-pester-full.txt` |
| FR-005 | US1-AC6 | `build/tests/Solution.Tests.ps1` `NativeProjects_Configured_CompileAtWarningLevel4AndManagedTreatWarningsAsErrors` | `final-pester-full.txt` |
| FR-007 | US1-AC1 | `build/tests/Solution.Tests.ps1` `Packages_Referenced_PinnedInVersionsPropsWithOneLockFilePerManagedProject`; `BuildCommand.Tests.ps1` `Restore_LockedModeCleanTree_Succeeds` | `final-pester-full.txt` |
| FR-008 | US1-AC7 | `build/tests/BuildCommand.Tests.ps1` `Build_InvalidConfigurationOrPlatformParameter_IsRejected`, `Build_TestSwitchWithFailingTest_ExitsNonZero` | `final-pester-full.txt` |
| FR-008, FR-009 | US1-AC3 | `build/tests/BuildCommand.Tests.ps1` `Build_TestSwitch_RunsUnitTestsAndExcludesIntegration` | `final-pester-full.txt`, `final-tests-debug.txt` |
| FR-009 | US1-AC4 | `build/tests/BuildCommand.Tests.ps1` `Build_IntegrationSwitch_LogsIntegrationCategoryIncludedAndZeroTestsPass` | `final-pester-full.txt` |
| FR-010 | US1-AC5 | `build/tests/BuildCommand.Tests.ps1` `Preflight_MissingComponent_NamesComponentAndExitsWithCode2` | `final-pester-full.txt` |
| FR-008 | US1-AC8 | `build/tests/BuildOutputs.Tests.ps1` `Build_RepeatedWithoutClean_SucceedsWithSameOutputSet` | `final-pester-full.txt` |
| FR-002 | US2-AC1 | `build/tests/Solution.Tests.ps1` `Solution_Opened_OffersOnlyDebugAndReleaseX86WithWin32AndX86Mappings` | `final-pester-full.txt` |
| FR-002, SC-002 | US2-AC2 | `build/tests/BuildOutputs.Tests.ps1` `ReleaseNativeDlls_Inspected_AllReportX86MachineType` | `final-outputs-release.txt`, `final-outputs-debug.txt` |
| FR-002, SC-002 | US2-AC3 | `build/tests/BuildOutputs.Tests.ps1` `ReleaseLauncherAndBridge_Inspected_LauncherRequires32BitAndBridgeIsX86MixedMode` | `final-outputs-release.txt` |
| FR-006, SC-003 | US2-AC4 | `build/tests/BuildOutputs.Tests.ps1` `BothConfigurations_Listed_EveryExeAndDllHasPdbExceptHeaderOnlyCommon` | `final-outputs-debug.txt`, `final-outputs-release.txt` |
| FR-002, SC-002 | US2-AC5 | `build/tests/BuildOutputs.Tests.ps1` `ManagedAssembliesAndExes_Inspected_AllReportX86MachineType` | `final-outputs-debug.txt` |
| FR-018, SC-006 | US3-AC1 | `build/tests/BuildOutputs.Tests.ps1` `ReleaseLauncher_Run_ExitsZeroWithEmptyStderr`; `Solution.Tests.ps1` `Launcher_MainMethod_HasStaThreadAttribute` | `us3-verify.md`, `final-pester-full.txt` |
| FR-015, SC-005 | US4-AC1 | `build/tests/Solution.Tests.ps1` `Workflow_PullRequest_BuildsDebugAndReleaseAndUploadsLauncherAndPdbs` (workflow structure only) | `us4-verify.md`, `final-pester-full.txt`; CI run URL pending (T043) |
| FR-007 | US4-AC2 | `build/tests/BuildCommand.Tests.ps1` `Restore_LockFileDrift_FailsNamingTheOutOfDateLockFile`, `Restore_NoDrift_ReturnsNoMessage` | `us4-verify.md`, `final-pester-full.txt` |
| FR-016 | US4-AC3 | `build/tests/Solution.Tests.ps1` `Workflow_MissingComponents_AreInstalledBeforeBuildAndCheckResultIsRecordedInAdr`; `docs/decisions/ADR-0002-ci-runner.md` | `us4-verify.md`, `final-pester-full.txt` |
| FR-011 | US5-AC1 | `tests/managed/Workshop.Acceptance/Shell/ShellMenuTests.cs` `ShellMenu_TopLevelMenusOpened_ListEveryMvpCommand` (FlaUI, UI lock) | `final-ui.txt`, `us5-ui.txt`, `ui/ui-20261211-140331/summary.md` |
| FR-011 | US5-AC2 | `ShellMenuTests.cs` `ShellMenu_SessionNotReady_DisablesEveryCommandExceptExit` (FlaUI, UI lock); `SessionCoordinatorTests` `IsReady_StubSession_ReturnsFalse` | `final-ui.txt`, `final-tests-debug.txt`, `ui/ui-20261211-140331/summary.md` |
| FR-011, FR-012 | US5-AC3 | `tests/native/Workshop.Native.Tests/Shell/StubCommandTests.cpp` `NotAvailableYet_EveryStubHandlerInvokedDirectly_ShowsMessageOnce`, `StubHandler_Invoked_LeavesSessionStateUnchanged` | `final-tests-debug.txt` |
| FR-013, SC-008 | US5-AC4 | `tests/native/Workshop.Native.Tests/Ids/ResourceIdTests.cpp` `Ids_AllHeadersIncludedTogether_StayInReservedRangesWithInclusiveBoundaries`, `Ids_AllHeadersIncludedTogether_ShareNoValue` | `final-tests-debug.txt` |
| FR-013 | US5-AC5 | `build/tests/Solution.Tests.ps1` `ResourceScripts_Inspected_PerFeatureRc2FilesExistAreEmptyAndIncludedByTheirRc` | `final-pester-full.txt` |
| FR-011 | US5 (no numeric literals) | `build/tests/Solution.Tests.ps1` `MenuAndHandlerSources_Scanned_ContainNoNumericLiteralCommandIds` | `final-pester-full.txt` |
| FR-014 | US5 (stub files) | `build/tests/Solution.Tests.ps1` `StubSources_Listed_AllElevenStubFilesExist` | `final-pester-full.txt` |
| FR-016, FR-017, FR-020 | Docs | `build/tests/Solution.Tests.ps1` `Docs_Inspected_ContainProjectMapRequiredComponentsAndMenuIdTable` | `final-pester-full.txt` |
| FR-018 | US3 (test host) | `build/tests/BuildOutputs.Tests.ps1` `ShellDll_ExportTableRead_ReleaseHasNoTestHostDebugHasIt` | `final-pester-full.txt` |
| FR-019, FR-021 | Polish | `build/tests/Solution.Tests.ps1` `Docs_Inspected_ContainOwnershipRuleAndEvidenceFiles` | `final-pester-full.txt`, `operator-actions.md`, `final-verify.md` |
| FR-019, SC-001 | Evidence | Build logs, machine-type and 32-bit flag output, test output, UI-lock logs | `final-build-debug.txt`, `final-build-release.txt`, `final-outputs-debug.txt`, `final-outputs-release.txt`, `final-tests-debug.txt`, `final-ui.txt`, `final-verify.md` |
| FR-001..FR-021, SC-001..SC-008 | Final verify (HEAD 5c95b72) | Debug and Release builds, `Test-BuildOutputs.ps1` both configs, native tests (5 pass, unfiltered and feature filter), FlaUI `ShellMenuTests` under the UI lock (2 pass), full Pester `Invoke-BuildTests.ps1` (32 pass) | `verify/final-build-debug.txt`, `verify/final-build-release.txt`, `verify/final-outputs-debug.txt`, `verify/final-outputs-release.txt`, `verify/final-tests-debug-all.txt`, `verify/final-tests-feature.txt`, `verify/final-ui.txt`, `verify/final-pester-full.txt`, `verify/final-pester-build.xml`, `verify/final-summary.txt` |

## Not automated

| Requirement | Scenario | Manual evidence |
| --- | --- | --- |
| FR-015, FR-019, SC-005 | US4-AC1 CI run on a pull request is green and its artifacts hold the Release launcher and PDBs | Pending: T043 (push and CI run) is not done and nothing has been pushed, so no CI run URL exists. Recorded in `docs/evidence/WSA-02/operator-actions.md`. |
