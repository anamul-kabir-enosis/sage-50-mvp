# WSA-08 unit-only run evidence (2026-12-16)

**Issue**: #9 | **Branch**: `wsa-08-managed-company-provisioning-application` | **Code HEAD verified**: `ba96525`
Commands from `feature-env.ps1` (WSA_FEATURE_DIR, WSA_CATALOG_DB=wsa_catalog_wsa08, WSA_TEST_DB_PREFIX=wsa_test_wsa08_). Full logs stay in `specs/wsa-08-managed-company-provisioning-application/.scratchpad/` and are not committed. Digests only.

## Builds (`build/build.ps1`, digest from `Get-VerifyDigest.ps1`)

| Configuration | Result | Digest |
| --- | --- | --- |
| Debug | PASS, exit 0 | 0 Warning(s), 0 Error(s) |
| Release | PASS, exit 0 | 0 Warning(s), 0 Error(s) |

## Unit-managed filters (Debug and Release)

| Filter | Configuration | Result | Digest |
| --- | --- | --- | --- |
| `TestCategory=Unit&FullyQualifiedName~Company` | Debug | PASS, exit 0 | Total tests 58, Passed 58; Total tests 6, Passed 6 |
| `TestCategory=Unit&FullyQualifiedName~Provisioning` | Debug | PASS, exit 0 | Total tests 6, Passed 6; Total tests 43, Passed 43 |
| `TestCategory=Unit&FullyQualifiedName~Provisioning` | Release | PASS, exit 0 | Total tests 6, Passed 6; Total tests 43, Passed 43 |

Release `Release_Assembly_ContainsNoFaultPointNames` (T012, PO-10, US5-AC8) passes in the Release run. The Release build clears it, and it was not forced green.

Counts are per test assembly, as vstest reports them. The `Company` filter covers `Workshop.Core.Tests/Company`. The `Provisioning` filter covers `Workshop.Data.Tests/Provisioning`.

## Verified ACs (19, unit-managed, passed in this run)

US3-AC2, US3-AC3, US3-AC4, US3-AC5, US3-AC6, US3-AC7, US3-AC8, US3-AC9, US3-AC10, US3-AC11, US3-AC12, US3-AC13, US3-AC16, US3-AC17, US3-AC18, US3-AC15, US4-AC8, US4-AC9, US5-AC8. Each row in `docs/traceability/WSA-08.md` names its test.

## Unverified ACs (55) and reasons

- **integration-db, needs PostgreSQL** (admin password not set in `.env`): US1-AC1, US1-AC2, US1-AC3, US1-AC4, US1-AC5, US1-AC8, US2-AC1, US2-AC2, US2-AC3, US2-AC4, US2-AC5, US2-AC11, US2-AC12, US2-AC23, US2-AC24, US3-AC1, US3-AC14, US4-AC1, US4-AC2, US4-AC3, US4-AC5, US4-AC6, US4-AC10 (retired, out of scope).
- **integration-db, needs PostgreSQL plus a CC-2 fault mode** (WSA-07, issue #56): US1-AC6, US1-AC7, US2-AC6, US2-AC7, US2-AC8, US2-AC9, US2-AC10, US2-AC13, US2-AC14, US2-AC15, US2-AC16, US2-AC17, US2-AC18, US2-AC19, US2-AC20, US2-AC21, US2-AC22, US2-AC25, US2-AC26.
- **Test-owned session stub, needs PostgreSQL**: US4-AC4, US4-AC7.
- **Native bridge, CC-4** (WSA-03, `tests/native/Workshop.Native.Tests/Interop/`, outside owned paths): US5-AC1, US5-AC2, US5-AC4 (also PostgreSQL), US5-AC3, US5-AC5, US5-AC6 (also PostgreSQL), US5-AC7, US5-AC9, US5-AC10, US5-AC11 (also PostgreSQL and CC-2), US5-AC12 (also PostgreSQL and CC-2).

## Known open items (not fixed in this wave)

- T052 and T053 (native bridge export and its test): blocked on issue #59.
- Integration-db tasks (T060, T063 and the integration rows above): PostgreSQL admin password not set in `.env`.
- CC-1 (creator-record table, WSA-06, issue #58).
- The `schema_info` insert (WSA-06).
- CC-2 (migrate and validate points, after-create modes, catalog refusal, reserve barrier; WSA-07, issue #56).
- CC-3 (session token; WSA-09, issue #57).
- FR-013 log path (CC-6, launcher owner).
