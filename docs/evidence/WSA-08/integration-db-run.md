# WSA-08 integration-db run and native bridge build (2026-12-16)

**Issue**: #9 | **Branch**: `wsa-08-managed-company-provisioning-application` | **Code HEAD for the integration run**: `4843c78` | **Code HEAD after the native header**: `a23b364`
Commands from `feature-env.ps1` (WSA_CATALOG_DB=wsa_catalog_wsa08, WSA_TEST_DB_PREFIX=wsa_test_wsa08_). PostgreSQL 18 is up and `tools/dev-setup.ps1` exits 0. Full logs stay in `specs/wsa-08-managed-company-provisioning-application/.scratchpad/` and are not committed. Digests only.

## Integration-db run (Debug)

Command: `build/build.ps1 -Configuration Debug -Test -Integration -Filter "TestCategory=Integration&FullyQualifiedName~Provisioning"`

| Result | Digest |
| --- | --- |
| FAIL, exit 1 (7 of WSA-08's 19 integration tests failed) | Total tests 20, Passed 13, Failed 7 |

The total of 20 includes `ProvisioningOperation_Reused_IsRejected`, which is WSA-06's test in `tests/managed/Workshop.Data.Tests/Migrations/CatalogConstraintTests.cs` and matched the filter by name. It is not counted as a WSA-08 result. WSA-08's own integration tests: 12 passed, 7 failed.

Passed (12):
- Catalog: `Reserve_CodeInUseInAnyCase_RejectsSecondRequest`, `Reserve_ProvisioningRow_RejectsSecondRequest`, `Reserve_ReservedRow_RejectsSecondRequest`, `ListReady_ProvisioningCompany_IsNotListed`, `ListReady_NoReadyCompany_ReturnsEmptyList`, `Find_ReadyCompany_ReturnsDatabaseNameStatusAndSchemaVersion`, `Find_FailedCompany_ReturnsFailedStatusNotListed`, `Find_UnknownIdentity_ReturnsNotFound`.
- Race (test-side `Barrier`, real concurrent Reserve and Takeover on PostgreSQL): `Reserve_TwoRequestsAtBarrier_ProducesOneReservation`, `Takeover_TwoRetriesAtBarrier_ProducesOneTakeover`.
- Company profile and migrated chart: `Profile_WriteAfterMigrate_ReadsBackTrimmedNameDateAndFiveAccountMappings`, `Validate_FreshStarterChartCompany_Passes`.

Failed (7), all with the same cause: `Provision` reached the creator-record step and returned "the creator record could not be written", because the `company_creator_record` table does not exist yet. This is CC-1 (issue #58, WSA-06). Nothing was worked around in product code and no `db/` file was edited.
- `ProvisionerIntegrationTests`: `Provision_ValidRequest_EndsReadyWithSchemaVersionAndChooserEntry` (US1-AC1), `Provision_PaddedDisplayName_StoresTrimmedNameAndFiveAccounts` (US1-AC2), `Provision_FirstPostingDate_ReadsBackUnchangedInUtcAndUtcMinus12` (US1-AC8), `Provision_PaddedLowerCaseCode_StoresUpperCaseAndReady` (US3-AC1), `Provision_TabPaddedCode_StoresAlderAndReady` (US3-AC14).
- `CatalogIntegrationTests`: `Provision_FailureBeforeReady_LeavesOpenCompanyUnchanged` (US4-AC4, also uses a test-owned session stub), `Provision_CodeOfOpenCompany_RejectedAndSnapshotUnchanged` (US4-AC7, also uses a test-owned session stub).

Not run: `ProvisionerFailureIntegrationTests` and `ProvisionerCleanupIntegrationTests` are not in the tree yet (US2-AC1 to US2-AC26). The `schema_info` row (WSA-06) was not exercised separately.

## Native bridge export (T052)

`src/native/Workshop.Common/interop/Provisioning.h` declares `WsProvisionRequest`, `WsProvisionResult`, `WsProvisionProgressFn` and `extern "C" WSA_BRIDGE_API long WsBridge_ProvisionCompany(...)`. No other file was changed. `BridgeExports.h` was not edited.

| Configuration | Result | Digest |
| --- | --- | --- |
| Debug | PASS, exit 0 | 0 Warning(s), 0 Error(s) |
| Release | PASS, exit 0 | 0 Warning(s), 0 Error(s) |

The header is not included by any compiled translation unit yet, so the builds prove the project still builds and do not compile the header on its own.

## Not done in this run

- T053 (bridge implementation, `src/bridge/Workshop.Bridge/BridgeProvisioning.cpp`) is blocked, so the export is declared but not defined. The plan does not decide three things the export needs: where the provisioner `ConnectionSettings` and credentials come from in the application; which production `ISessionTokenValidator` to use (none exists; WSA-09, issue #57, is open); and the FR-013 log sink (CC-6, launcher owner). The export is therefore not implemented.
- The native test of the export is not written. It would be in `tests/native/Workshop.Native.Tests/Interop/`, which is WSA-03's path (CC-4, issue #59), so it is unverified.
- CC-2 fault-mode rows (issue #56) and CC-3 session token (issue #57) remain unverified.
- Leftover test databases named `wsa_c_<hex>` were left on the local server by the failed runs. They are not removed by this run, because the product marks them as possible leftovers and the drop is not part of this step.
