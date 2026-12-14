# Traceability: WSA-06 — Catalog and company schema v1, shared migrations and starter chart

**Issue**: #7 | **Branch**: `wsa-06-catalog-company-schema-v1` | **Candidate**: `5fd9cec`, 196 tests of the feature filter passed in Debug and Release on 2026-12-14

**Verification of `c75bd4d`** (evidence and traceability added on top of the candidate), 2026-12-14. Feature filter in Debug: 196 of 196 passed (`verify/feature-filter-debug.log`). Release build: 0 warnings, 0 errors (`verify/release-build.log`).

**Current verification** (one test added by review refinement 1), 2026-12-14. Feature filter in Debug: 197 of 197 passed. Debug and Release builds: 0 warnings, 0 errors (`verify/refine-01-filter-debug.txt`).

Tests are classes of `Workshop.Data.Tests` under `tests/managed/Workshop.Data.Tests/Migrations/`. Evidence files are under `docs/evidence/WSA-06/`; "test output" means `verify/feature-filter-debug.log`, `test-debug.txt` and `test-release.txt`.

| Requirement | Scenario | Test | Evidence |
| --- | --- | --- | --- |
| FR-003, FR-008; SC-001, SC-006; #7 AC1 | US1-AC1 | `MigrationRunnerTests.Migration_EmptyDatabases_ReachCurrentVersionWithStarterChart` | test output, `starter-chart.txt` |
| FR-003; SC-001; #7 AC1 | US1-AC2 | `MigrationRunnerTests.Migration_SecondRun_ChangesNothing` | test output |
| FR-004; #7 AC1 | US1-AC3 | `MigrationRunnerTests.Migration_AlteredChecksum_IsRefused` | test output |
| FR-003; SC-007 | US1-AC4 | `MigrationRunnerTests.Migration_StepFailsPartWay_LeavesNothingOfThatStep` | test output |
| FR-004 | US1-AC5 | `MigrationRunnerTests.Migration_NewerDatabase_IsRefused` | test output |
| CO-02; FR-006; SC-004; #7 AC5 | US1-AC6 | `SchemaVersionTests.SupportedSchemaVersion_NativeAndManaged_AreBothTwo` | test output, `schema-version-header-check.txt` |
| FR-004 | US1-AC7 | `MigrationRunnerTests.Migration_CrlfTextOverLfHistory_AppliesNothing` | test output |
| IN-03; FR-016 | US1-AC8 | `SchemaStructureTests.CompanySchema_Migrated_HasBothInvoiceListIndexes` | test output, `schema-company.txt` |
| FR-003; SC-007 | US1-AC9 | `MigrationRunnerTests.Migration_RerunAfterFailure_AppliesOnlyPendingVersions` | test output |
| FR-008; SC-006 | US1-AC10 | `SchemaStructureTests.StarterAccounts_Migrated_CarryNormalSideAndSystemFlag` | test output, `starter-chart.txt` |
| FR-003, FR-006 | US1-AC11 | `MigrationRunnerTests.Migration_VersionOneWithCustomer_UpgradesAndKeepsData` | test output |
| CO-02; FR-002, FR-007, FR-023 | US1-AC12 | `SchemaStructureTests.Schema_Migrated_HoldsEveryListedRecordTypeAndField` | test output, `schema-catalog.txt`, `schema-company.txt` |
| FR-006; SC-004 | US1-AC13 | `SchemaVersionTests.AssertVersionsAgree_ManagedTwoNativeThree_FailsNamingBoth` | test output |
| MD-04; FR-009; SC-002; #7 AC2 | US2-AC1 | `MasterRecordConstraintTests.BusinessCode_DuplicateInRecordType_IsRejected` | test output |
| T01; FR-001, FR-017 | US2-AC2 | `CatalogConstraintTests.CompanyCode_DuplicateInOtherCasing_IsRejected` | test output |
| MD-04; FR-010; #7 AC2 | US2-AC3 | `MasterRecordConstraintTests.Terms_OutsideRange_IsRejected` | test output |
| MD-04; FR-010; #7 AC2 | US2-AC4 | `MasterRecordConstraintTests.PriceOrCost_InvalidAmount_IsRejectedNotRounded` | test output |
| FR-010; #7 AC2 | US2-AC5 | `MasterRecordConstraintTests.Stock_ChangeBelowZero_IsRejected` | test output |
| FR-011; #7 AC2 | US2-AC6 | `JournalConstraintTests.Journal_Unbalanced_IsRejectedAtCommit` | test output |
| FR-010, FR-011 | US2-AC7 | `JournalConstraintTests.JournalLine_NotExactlyOnePositiveSide_IsRejected` | test output |
| IN-03; FR-012; #7 AC2 | US2-AC8 | `InvoiceConstraintTests.Invoice_SameCustomerAndReference_IsRejected` | test output |
| IN-03; FR-012; #7 AC2 | US2-AC9 | `InvoiceConstraintTests.Invoice_SameReferenceOtherCustomer_IsStored` | test output |
| IN-05; FR-013; #7 AC2 | US2-AC10 | `InvoiceConstraintTests.Invoice_ReusedSaveOperation_IsRejected` | test output |
| IN-04; FR-015 | US2-AC11 | `InvoiceConstraintTests.Record_ReferringToMissingRecord_IsRejected` | test output |
| IN-02, IN-03, IN-05; FR-012, FR-013 | US2-AC12 | `InvoiceConstraintTests.Invoice_DefectiveIdentityValue_IsRejected` | test output |
| IN-04; FR-014 | US2-AC13 | `InvoiceConstraintTests.InvoiceSnapshot_LaterMasterChange_IsUnchanged` | test output |
| T01; FR-001; #7 AC2 | US2-AC14 | `CatalogConstraintTests.CompanyCode_Identical_IsRejected` | test output |
| CO-02; FR-001 | US2-AC15 | `CatalogConstraintTests.DatabaseName_SharedByTwoCompanies_IsRejected` | test output |
| IN-02; FR-021 | US2-AC16 | `InvoiceConstraintTests.InvoiceLine_QuantityNotPositive_IsRejected` | test output |
| FR-021 | US2-AC17 | `MasterRecordConstraintTests.Value_OutsideAllowedSet_IsRejected` | test output |
| FR-008 | US2-AC18 | `MasterRecordConstraintTests.PostingRole_SecondMapping_IsRejected` | test output |
| FR-011 | US2-AC19 | `JournalConstraintTests.Journal_WithoutLines_IsRejectedAtCommit` | test output |
| FR-011 | US2-AC20 | `JournalConstraintTests.CommittedJournal_LaterLineChange_IsRejected` | test output |
| IN-03; FR-017 | US2-AC21 | `InvoiceConstraintTests.InvoiceKey_Change_IsRejected` | test output |
| FR-017 | US2-AC22 | `MasterRecordConstraintTests.Customer_WithoutBillingAddress_IsRejected` | test output |
| FR-022 | US2-AC23 | `DeleteRestrictionTests.Delete_ReferencedOrPostedRecord_IsRejected` | test output |
| FR-023 | US2-AC24 | `InvoiceConstraintTests.InvoiceDates_OtherSessionTimeZone_AreUnchanged` | test output |
| FR-010; SC-002 | US2-AC25 | `MasterRecordConstraintTests.Value_OnBoundary_IsStored` | test output |
| CO-02, CO-04; FR-007 | US2-AC26 | `MasterRecordConstraintTests.IdentityRecord_Second_IsRejected` | test output |
| T04; FR-019; SC-003; #7 AC4 | US3-AC1 | `ReferenceDataTests.ReferenceData_Loaded_HoldsRecordsAndOpeningJournal` | test output |
| T08; CO-04; FR-009; SC-008; #7 AC3 | US3-AC2 | `ReferenceDataTests.TwoCompanies_SameCodes_StayIsolated` | test output |
| FR-019 | US3-AC3 | `EmbeddedMigrationsTests.Assembly_ShippedLibrary_CarriesMigrationResource` | test output, `embedding-proof.txt` |
| FR-019 | US3-AC4 | `ReferenceDataTests.ReferenceData_SecondLoad_ChangesNothing` | test output |
| MD-04; FR-017; SC-002 | US4-AC1 | `WriterRulesTests.Code_NotNormalized_IsRejected` | test output |
| MD-04; FR-018; SC-002 | US4-AC2 | `WriterRulesTests.StaleEdit_OldVersion_ChangesNothing` | test output |
| MD-04; FR-017; SC-002 | US4-AC3 | `WriterRulesTests.SavedRecord_CodeChangeOrBlankName_IsRejected` | test output |
| FR-018 | US4-AC4 | `WriterRulesTests.RecordVersion_UpdateWithoutVersion_Advances` | test output |
| FR-001, FR-017; SC-002 | US4-AC5 | `CatalogConstraintTests.CompanyCode_OutsideForm_IsRejected` | test output |
| FR-019 | Supporting: partial load | `ReferenceDataTests.ReferenceData_ConflictingRecordExists_LoadsNothing` | test output |
| FR-010 | Supporting: not a number | `MasterRecordConstraintTests.Amount_NotANumber_IsRejected` | test output |
| FR-011 | Supporting: missing amount | `JournalConstraintTests.JournalLine_NullAmount_IsRejected` | test output |
| FR-011 | Supporting: concurrent line moves | `JournalConstraintTests.Journal_ConcurrentLineMoves_SecondWriterIsRejected` | `verify/refine-01-filter-debug.txt` |
| IN-05 | Supporting (ARC013): one journal per source | `JournalConstraintTests.Journal_SecondForOneSource_IsRejected` | test output |
| IN-05 | Supporting (ARC013): `source_id` form | `JournalConstraintTests.SourceId_Malformed_IsRejected` | test output |
| CO-02; FR-001 | Supporting (ARC013): fixed `company_id` | `CatalogConstraintTests.CompanyIdentity_Change_IsRejected` | test output |
| FR-001 | Supporting: retired company keeps its code | `CatalogConstraintTests.CompanyCode_HeldByRetiredCompany_IsRejected` | test output |
| FR-001 | Supporting: update time | `CatalogConstraintTests.CompanyUpdate_SetsUpdatedAt` | test output |
| FR-003 | Supporting: migration as `workshop_app` | `AppRoleMigrationTests.Migration_AppRoleWithCreateGrant_ReachesCurrentVersion` | test output |

## Beyond the wording of FR-001 to FR-023 (ARC013)

The signed-off plan adds these rules; their tests are the rows marked ARC013.

- One journal per `(source_type, source_id)`: `uq_journal_entry_source`.
- `source_id` form per `source_type`: `ck_journal_entry_source_id_form`, `ck_stock_movement_source_id_form`.
- Fixed `company_id` in the catalog, `schema_info` and the company profile: `ck_company_company_id_fixed`, `ck_schema_info_company_id_fixed`, `ck_company_profile_company_id_fixed`.

Trigger rejections report the rule name (`ck_...`), not the trigger name (`tr_...`), as constraint name and in the message; `db/README.md` lists them.

## Residual risk (PRD003)

The database does not check `reference_norm` against `reference` (research R11), so a faulty writer can store one reference twice for one customer. `db/README.md` states the writer obligation.

## Not automated

| Requirement | Scenario | Manual evidence |
| --- | --- | --- |
| IN-04; FR-020; SC-005 | US5-AC1 | `guide-review.md`, checks 1 to 8; implementing agent, 2026-12-14 |
| CO-02; FR-020 | US5-AC2 | `guide-review.md`, check 9; implementing agent, 2026-12-14 |
| FR-020 | US5-AC3 | `guide-review.md`, checks 10 to 13; implementing agent, 2026-12-14 |
| FR-005 | No scenario | `fr005-native-ddl-search.txt`; implementing agent, 2026-12-14 |
