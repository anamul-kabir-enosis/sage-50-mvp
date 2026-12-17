# WSA-07 contract-change #56: final verify (T073, T074)

Run on 2026-12-16 at code commit 143dbc0 (waves 9, 10 and 12 on top of developemnt 41e59d9), from the worktree root, after dot-sourcing feature-env.ps1 (WSA_CATALOG_DB=wsa_catalog_wsa07, WSA_TEST_DB_PREFIX=wsa_test_wsa07_; the three PostgreSQL passwords were loaded from the git-ignored .env and are not printed in any log). One log per row is in verify/. Executed counts are summed over the test assemblies that vstest visited (assemblies without a matching test are skipped by the filter).

No mouse- or keyboard-driven test was added or run (context pack [desktop_safety_skip_mouse]). The SelfTestFault UI regression row was not needed: no wave touched the self-test path.

## Rows of plan.md "Verification (contract-change #56)"

| Row | Command (Debug unless stated) | Exit | Executed / passed / failed | Warnings | Log |
| --- | --- | --- | --- | --- | --- |
| build-only Debug | build.ps1 -Configuration Debug -Clean | 0 | 0 tests | 0 | verify/01-build-debug-clean.log |
| build-only Release | build.ps1 -Configuration Release -Clean | 0 | 0 tests | 0 | verify/02-build-release-clean.log |
| unit-native (CC56-AC1 native) | -Test -Filter "FullyQualifiedName~FaultPointHookTests" | 0 | 4 / 4 / 0 | 0 | verify/03-unit-native-FaultPointHookTests-Debug.log |
| unit-managed (CC56-AC1..AC11, AC13, AC14) | -Test -Filter "TestCategory=Unit&FullyQualifiedName~Testing.FaultPointsTests" | 0 | 26 / 26 / 0 | 0 | verify/04-unit-managed-Testing-FaultPointsTests-Debug.log |
| unit-managed regression (WSA-03 parser) | -Test -Filter "FullyQualifiedName~Interop.FaultPointsTests" | 0 | 2 / 2 / 0 | 0 | verify/05-unit-managed-Interop-FaultPointsTests-Debug.log |
| integration-db (CC56-AC12) | -Test -Integration -Filter "TestCategory=Integration&FullyQualifiedName~CatalogRefusal" | 0 | 5 / 5 / 0 | 0 | verify/06-integration-db-CatalogRefusal-Debug.log |
| Release scan (CC56-AC15) | -Configuration Release -Test -Filter "TestCategory=Unit&FullyQualifiedName~ReleaseBinaryScanTests" | 0 | 3 / 3 / 0 | 0 | verify/07-unit-managed-ReleaseBinaryScanTests-Release.log |
| regression Interop, Debug | -Test -Filter "FullyQualifiedName~Interop" | 0 | 24 / 24 / 0 | 0 | verify/08-regression-Interop-Debug.log |
| regression Interop, Release | -Configuration Release -Test -Filter "FullyQualifiedName~Interop" | 0 | 18 / 18 / 0 | 0 | verify/09-regression-Interop-Release.log |
| feature filter (test-profile.md final batch), under Invoke-UiLock -Owner WSA-07 | -Test -Integration -Filter "...Acceptance.Harness|...Acceptance.Smoke|...Testing.FaultPointsTests|...FaultPointHookTests" | 0 | 71 / 71 / 0 (41 Acceptance, 26 Core, 4 native) | 0 | verify/10-feature-filter-Debug.log |
| build tests, under the UI lock | build/tests/Invoke-BuildTests.ps1 | 1 | 32 Pester tests: 31 passed, 1 failed (known external, below) | 0 | verify/11-build-tests.log, verify/11-build-tests-pester.xml |

The feature filter's UI tests post window messages only. Row 07 executes 3 tests: Scan_ReleaseProductBinaries_FindsNoFaultHookText plus the two Debug positive controls (T076).

## Release scan (T074, CC56-AC15)
release-scan-cc56.txt: 0 hits of all 27 terms (hook-only markers replace the broad FaultPoint and FaultHook, operator decision t069_scan_terms) in the 10 product binaries of out/Release; positive control (the 7 contract-change #56 terms) found in out/Debug/Workshop.Contracts.dll. The txt is an independent byte scan with the test's term list and encodings; the test result is the 3 of 3 above.

## The 13 point names (CC56-AC1)
Native FaultPoints.h IsKnownPoint and managed FaultPoints.Names hold the same 13: provision.after_create_db, provision.before_ready, posting.after_stock_write, posting.before_commit, item.before_commit, open.after_native_connect, open.after_managed_connect, close.during_critical_write, diag.selftest, provision.migrate, provision.validate, provision.reserve_barrier, provision.catalog_refusal (last four new). Proof: managed Names_AfterContractChange56_EqualsTheDocumentedThirteenNames; native Reach_AllNamesSetToFail_ReturnsInjectedCodeForEach and Reach_ManagedOnlyModeAtNewPoint_ReturnsZero.

## Cross-ticket proof
WSA-08's US1-AC6, AC7 and US2 integration rows going green belongs to WSA-08 after it adopts the names. WSA-07 proves the modes themselves. No WSA-08 file was edited.

## Known external failures
(a) Build test Build_IntegrationSwitch_LogsIntegrationCategoryIncludedAndZeroTestsPass fails (Pester 1 failed of 32, exit 1). It runs the whole integration set (verify/11-build-tests.log: Total tests 234, Passed 227, Failed 7). The 7 failures, all in Workshop.Data.Tests, message "the creator record could not be written": Provision_CodeOfOpenCompany_RejectedAndSnapshotUnchanged, Provision_FailureBeforeReady_LeavesOpenCompanyUnchanged, Provision_FirstPostingDate_ReadsBackUnchangedInUtcAndUtcMinus12, Provision_PaddedDisplayName_StoresTrimmedNameAndFiveAccounts, Provision_PaddedLowerCaseCode_StoresUpperCaseAndReady, Provision_TabPaddedCode_StoresAlderAndReady, Provision_ValidRequest_EndsReadyWithSchemaVersionAndChooserEntry. Cause per the diagnosis in wave 10 (not re-checked in this run): company_creator_record is defined nowhere under db/ (WSA-06 contract-change #58, open). Side effect: each failed provisioning leaves a wsa_c_<guid> database (7 in this run), outside WSA_TEST_DB_PREFIX, not dropped here.
(b) Mouse- and keyboard-driven rows held back (desktop_safety_skip_mouse): T036 and the matching T050 rows; see ../verify/held-back.txt.
