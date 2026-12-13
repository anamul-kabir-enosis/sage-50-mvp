# WSA-05 native test rows (T080, T090)

Run of 2026-12-13, Debug|x86, working tree committed next (before the branch history was squashed), `vstest.console /Platform:x86` on `Workshop.Native.Tests.dll` (`final-verify.log`, "per-test listing: native Data classes"): **28 passed, 0 failed, 0 skipped**. The ten tests of `AdoConnectionFactoryTests`, `TestDbTests` and `NativeProofExportTests` (nine `Integration`, one `Unit`) also passed through `build.ps1 -Test -Integration`.

| Class | Method | Category | Scenario | Result |
| --- | --- | --- | --- | --- |
| AdoConnectionFactoryTests | BuildConnectionString_WsaCatalog_TargetsWsaCatalog | Unit | US4-AC1 | Passed |
| AdoConnectionFactoryTests | Open_UnregisteredDriver_IsDriverMissingNamingDriver | Integration | US3-AC1 | Passed |
| AdoConnectionFactoryTests | Open_WrongPassword_IsAuthFailedNamingRoleWithoutPassword | Integration | US3-AC2 | Passed |
| AdoConnectionFactoryTests | Open_ClosedPort_IsDbUnavailableNamingHostAndPort | Integration | US3-AC3 | Passed |
| AdoConnectionFactoryTests | Open_ThreeProvokedFailures_HaveDistinctKindsAndMessages | Integration | US3-AC4 | Passed |
| AdoConnectionFactoryTests | Open_MissingDatabase_IsOther | Integration | US3-AC4 | Passed |
| AdoErrorMappingTests | Map_MissingDatabaseReportedAs08001_IsOther | Unit | US3-AC4 | Passed |
| AdoErrorMappingTests | Map_DriverNotFoundDiagnostic_IsDriverMissing | Unit | US3-AC1 | Passed |
| AdoErrorMappingTests | Map_AuthDiagnostic_IsAuthFailedAndRedactsPassword | Unit | US3-AC2 | Passed |
| AdoErrorMappingTests | Map_ConnectionRefusedDiagnostic_IsDbUnavailable | Unit | US3-AC3 | Passed |
| AdoErrorMappingTests | Map_ThreeFailureKinds_AreDistinct | Unit | US3-AC4 | Passed |
| AdoErrorMappingTests | Map_MissingDatabase3D000_IsOtherNamingStateAndRedacted | Unit | US3-AC4 | Passed |
| AdoErrorMappingTests | Redact_PasswordLiteralAndPwdValues_AreMasked | Unit | US3-AC2 | Passed |
| AdoErrorMappingTests | BuildRedactedConnectionString_MasksPassword | Unit | US3-AC2 | Passed |
| DatabaseNameTests | Create_WsaCatalog_ReturnsValue | Unit | US4-AC1 | Passed |
| DatabaseNameTests | Create_NameWithSemicolonAndSpaces_IsRejectedNamingCharacter | Unit | US4-AC2 | Passed |
| DatabaseNameTests | Create_EmptyName_IsRejectedStatingFormAndLength | Unit | US4-AC3 | Passed |
| DatabaseNameTests | Create_64Characters_IsRejectedAnd63Accepted | Unit | US4-AC5 | Passed |
| DateFormatTests | FormatCanonicalProofRow_BoundaryDates_AreDateOnly | Unit | US2-AC5 | Passed |
| DateFormatTests | FormatCanonicalProofRow_AmountSignAndScale_AreExact | Unit | US2-AC3 | Passed |
| DropPolicyTests | IsDroppable_PostgresAndCatalogNames_IsFalse | Unit | US5-AC2 | Passed |
| DropPolicyTests | IsDroppable_EachNameInSharedCasesFile_MatchesExpectedAnswer | Unit | US5-AC4 | Passed |
| DropPolicyTests | IsDroppable_ConfiguredCatalogWithAllowedPrefix_IsFalse | Unit | US5-AC2 | Passed |
| NativeProofExportTests | NativeProofExport | Integration | US2-AC1 | Passed |
| NativeProofExportTests | ReadProofRowCanonical_Amount1250_IsExactlyTwoDecimals | Integration | US2-AC3 | Passed |
| NativeProofExportTests | ReadProofRowCanonical_TimeZoneUtcMinus12AndPlus14_DateUnchanged | Integration | US2-AC5 | Passed |
| QuotedIdentifierTests | Quote_WsaCAlder_IsDoubleQuotedInTestDbStatements | Unit | US4-AC4 | Passed |
| TestDbTests | Create_ThenDestroy_DatabaseExistsWithGuidNameThenIsGone | Integration | US5-AC1 | Passed |

## Missing database (closed by T084)

psqlODBC reports a missing database with SQLSTATE `08001`, not `3D000`. `MapAdoFailure` now recognises the server's `database "<name>" does not exist` text and returns `Other`; the two rows added for T084 prove it on the mapper and on a real open. The check relies on the English server message: a server with translated messages would still report `DbUnavailable`.

## Stubs

`Data/AdoNativeSourcesTests.cpp` compiles the NativeData sources into the test DLL until contract change #36 lands. It and `Data/DataPlaceholderTests.cpp` hold no test.
