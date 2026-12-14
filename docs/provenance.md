# Provenance

Every source file group of the repository and where it comes from. Constitution VII requires that everything is written for this repository and that every third-party package is recorded here.

**Status**: skeleton. Each ticket adds the rows for the file groups it creates. WSA-20 finalises this file.

Origin is one of: `written for this repo`, `generated`, `third-party package`. No repository license file exists yet; `Repository license` means the license that WSA-20 records for the repository. A file group written for this repository that needs a third-party tool at run time names that tool, its license and whether it is vendored in the *License* column.

| Source file group | Origin | License | Ticket |
| --- | --- | --- | --- |
| `CLAUDE.md`, `AGENTS.md`, `README.md` | written for this repo | Repository license | WSA-01 |
| `docs/spec/workshop-accounting-mvp-specification.md` | written for this repo | Repository license (MVP specification v2.1, frozen) | WSA-01 |
| `docs/agentic-workflow.md`, `docs/provenance.md`, `docs/spec/README.md`, `docs/decisions/**`, `docs/traceability/**`, `docs/evidence/README.md` | written for this repo | Repository license | WSA-01 |
| `docs/evidence/WSA-01/**` | generated | Repository license (output of the WSA-01 checks and test runs) | WSA-01 |
| `.github/ISSUE_TEMPLATE/**`, `.github/pull_request_template.md` | written for this repo | Repository license | WSA-01 |
| `.gitignore` base block (the `## …` header, lines 1–8, and the rules from `# Build results` to `# NUnit`; pre-existing before WSA-01) | third-party package | CC0-1.0. Derived from the github/gitignore `Dotnet.gitignore` and `VisualStudio.gitignore` templates; not a commercial accounting source | WSA-01 (recorded) |
| `.gitignore` `# Visual Studio / C++` block and `# Agentic workflow` block (with the `!docs/evidence/**` rule) | written for this repo | Repository license | WSA-01 |
| `.gitattributes`, `.editorconfig` | written for this repo | Repository license | WSA-01 |
| `tools/ready-tickets.ps1` | written for this repo | Repository license. Requires the GitHub `gh` CLI (third-party, MIT), not vendored | WSA-01 |
| `tools/tests/**` | written for this repo | Repository license. Depends on Pester >= 5 (third-party PowerShell module, Apache-2.0), not vendored | WSA-01 |
| Npgsql 8.0.9 (`build/versions.props` `NpgsqlVersion`; used by `Workshop.Data`). Source: nuget.org package `Npgsql` | third-party package | PostgreSQL License. Restored from nuget.org, not vendored | WSA-05 |
| Npgsql transitive packages pinned by `src/managed/Workshop.Data/packages.lock.json`: `Microsoft.Bcl.AsyncInterfaces` 8.0.0, `Microsoft.Bcl.HashCode` 1.1.1, `Microsoft.Extensions.DependencyInjection.Abstractions` 8.0.0, `Microsoft.Extensions.Logging.Abstractions` 8.0.0, `System.Buffers` 4.5.1, `System.Collections.Immutable` 8.0.0, `System.Diagnostics.DiagnosticSource` 8.0.0, `System.Memory` 4.5.5, `System.Numerics.Vectors` 4.5.0, `System.Runtime.CompilerServices.Unsafe` 6.0.0, `System.Text.Encodings.Web` 8.0.0, `System.Text.Json` 8.0.5, `System.Threading.Channels` 8.0.0, `System.Threading.Tasks.Extensions` 4.5.4, `System.ValueTuple` 4.5.0. Source: nuget.org | third-party package | MIT. Restored from nuget.org, not vendored | WSA-05 |
| psqlODBC x86 driver (`PostgreSQL Unicode(x86)`, version 18.00.0009 on the author machine). Source: public PostgreSQL ODBC downloads at postgresql.org | third-party package | LGPL-2.0-or-later (psqlODBC project terms). Installed on the machine, not vendored | WSA-05 |
| PostgreSQL 18 Windows installer. Source: public PostgreSQL download page at postgresql.org (public documentation only) | third-party package | Installer distributed under its publishers terms; PostgreSQL itself is under the PostgreSQL License. Installed on the machine, not vendored | WSA-05 |
| `src/native/Workshop.Common/com/**` (IDL and native headers of the session-status service; the MIDL output is build output and is not committed) | written for this repo | Repository license | WSA-04 |
| `src/managed/Workshop.ComServices/**`, `src/managed/Workshop.Launcher/ComHost.cs`, `src/bridge/Workshop.Bridge/BridgeCom.cpp` | written for this repo | Repository license | WSA-04 |
| `tests/managed/Workshop.Core.Tests/ComServices/**`, `tests/native/Workshop.Native.Tests/Shell/SessionStatusCommandTests.cpp`, `tests/managed/Workshop.Acceptance/Com/**` | written for this repo | Repository license | WSA-04 |
| `docs/evidence/WSA-04/**` | written for this repo (manual check documents) and generated (command output and logs) | Repository license | WSA-04 |
| COM identifiers in `WorkshopSession.idl`, repeated in the managed declarations: IID of `IWorkshopSessionStatus` `{5A2EF551-AA01-4CCF-BEB4-A2A2A3F9EEC9}`, LIBID of `WorkshopSessionLib` `{0BB793ED-E7AB-4CC6-A492-E51ADA67EA56}`, CLSID of `WorkshopSessionStatus` `{80637872-10A1-4E96-97C4-40B6B91BCB8D}` | generated (newly generated for this repository; not taken from another product or example) | Repository license | WSA-04 |
