# Dependencies

Exact pins for the database side. The single source for versions is `build/versions.props`; third-party provenance rows are in [provenance.md](provenance.md) (no duplicates here).

| Component | Exact version | Licence | Public source | Notes |
| --- | --- | --- | --- | --- |
| Npgsql | 8.0.9 (`NpgsqlVersion`) | PostgreSQL License | nuget.org `Npgsql` | Last line with a netstandard2.0 asset; referenced by `Workshop.Data` |
| Microsoft.Bcl.AsyncInterfaces | 8.0.0 | MIT | nuget.org | Transitive, fixed by `packages.lock.json` |
| Microsoft.Bcl.HashCode | 1.1.1 | MIT | nuget.org | Transitive |
| Microsoft.Extensions.DependencyInjection.Abstractions | 8.0.0 | MIT | nuget.org | Transitive |
| Microsoft.Extensions.Logging.Abstractions | 8.0.0 | MIT | nuget.org | Transitive |
| System.Buffers | 4.5.1 | MIT | nuget.org | Transitive |
| System.Collections.Immutable | 8.0.0 | MIT | nuget.org | Transitive |
| System.Diagnostics.DiagnosticSource | 8.0.0 | MIT | nuget.org | Transitive |
| System.Memory | 4.5.5 | MIT | nuget.org | Transitive |
| System.Numerics.Vectors | 4.5.0 | MIT | nuget.org | Transitive |
| System.Runtime.CompilerServices.Unsafe | 6.0.0 | MIT | nuget.org | Transitive |
| System.Text.Encodings.Web | 8.0.0 | MIT | nuget.org | Transitive |
| System.Text.Json | 8.0.5 | MIT | nuget.org | Transitive |
| System.Threading.Channels | 8.0.0 | MIT | nuget.org | Transitive |
| System.Threading.Tasks.Extensions | 4.5.4 | MIT | nuget.org | Transitive |
| System.ValueTuple | 4.5.0 | MIT | nuget.org | Transitive; at run time .NET Framework 4.8 supplies the assembly |
| PostgreSQL | 18.7 (`PostgreSqlReferenceVersion`; the pin is major 18, `PostgreSqlMajorVersion`) | PostgreSQL License | postgresql.org downloads | Installed on the machine |
| psqlODBC x86 driver | 18.00.0009 (`PsqlOdbcVersion`), driver `PostgreSQL Unicode(x86)` | LGPL-2.0-or-later | postgresql.org ODBC downloads | Installed on the machine, 32-bit ODBC view |
| ADO (ADODB) | 6.1, in-box with Windows | Part of Windows | Not downloaded | Imported by type library in `Workshop.NativeData` |

The expected package list used by `PackagePins.Verify` is generated from the `PackagePin` items in `build/versions.props`. Each item also carries the assembly version that the package ships (for example `System.Buffers` 4.5.1 ships 4.0.3.0); the check and the binding redirects use that number. One exception: .NET Framework 4.8 always loads its own `System.ValueTuple` (4.0.0.0) instead of the assembly in the 4.5.0 package, so the check expects 4.0.0.0 there.

The build takes the Npgsql version from `NpgsqlVersion` only. This file and [provenance.md](provenance.md) record the version and are updated when the pin changes.

## Notes

- Error kinds: the spec's three-kind list (FR-010, FR-018) is amended by one extra kind, `Other`, the catch-all for failures outside the three (plan D2). `DriverMissing` exists on the native path only.
- Process hop: the managed self-test reads the native row through a child `vstest.console` process (`NativeProofRowProcessReader`, `NativeProofExport`). WSA-03 (#4) is merged and delivered the bridge and a Debug `--diagnostics-selftest` round trip, but not the database proof path (`--diagnostics-selftest --db`, contract change CC-4, recorded and not opened as an issue). Delete the reader and the hop, and call the bridge, when that path exists.
- Temporary link stub: `Workshop.NativeData.lib` and the native test DLL use different CRT settings, so the test DLL compiles the NativeData sources itself (`Data/AdoNativeSourcesTests.cpp`). Remove it when contract change #36 lands.
