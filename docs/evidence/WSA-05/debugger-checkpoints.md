# WSA-05 debugger checkpoints (T080, T090)

**Status: locations only.** No debugger was attached for WSA-05, so no observed value, call stack or screenshot is recorded here.

Line numbers are those of the sources in the same revision as this file (updated after the second tech lead review of 2026-12-13). WSA-03 is merged, but neither the launcher nor the bridge calls these functions, so the hosts are the x86 test processes: run one test under the Visual Studio debugger.

| # | Break at | Reached by | Inspect |
| --- | --- | --- | --- |
| 1 | `src/native/Workshop.NativeData/AdoConnectionFactory.cpp:241` (`connection->Open`) | `AdoConnectionFactoryTests` | driver name, database name, timeout. The connection string holds the password: do not capture it. |
| 2 | `src/native/Workshop.NativeData/AdoConnectionFactory.cpp:250` (`FromComError`) | `Open_WrongPassword_…`, `Open_ClosedPort_…`, `Open_UnregisteredDriver_…` | HRESULT, ADO `Errors` collection |
| 3 | `src/native/Workshop.NativeData/AdoError.cpp:53` (`MapAdoFailure`) | the same three tests and `Open_MissingDatabase_IsOther` | `sqlState`, resulting `ErrorKind`, redacted message |
| 4 | `src/native/Workshop.NativeData/AdoConnectionFactory.cpp:293` (`command->Execute`) | `NativeProofExportTests` | the one `adInteger` parameter |
| 5 | `src/native/Workshop.NativeData/AdoConnectionFactory.cpp:311` (`FormatCanonicalProofRow`) | `NativeProofExportTests` | `VT_DECIMAL` scale 2, `VT_DATE` |
| 6 | `src/managed/Workshop.Data/Connections/NpgsqlConnectionFactory.cs:32` (`Open`) | `NpgsqlConnectionFactoryTests` | settings without capturing `Password` |
| 7 | `src/managed/Workshop.Data/Connections/ConnectionError.cs:42` (`Map`) | the wrong-password and closed-port tests | exception type, `SqlState`, inner exceptions |
| 8 | `src/managed/Workshop.Data/Connections/DiagnosticsSelfTest.cs:50` (`PackagePins.Verify` inside `Run`) and `:56` (`Compare`) | `DualPathProofTests`, `Run_FaultedPackageVersion_StopsBeforeAnyConnection` | the failing package name; both canonical rows |
| 9 | `tests/Fixtures/NativeProofRowProcessReader.cs:19` (`ReadLine`) | `Proof_BothPathsReadSameRow_PrintsMatch` | the child `vstest.console` process; to step into the native read, run `NativeProofExport` on its own |
