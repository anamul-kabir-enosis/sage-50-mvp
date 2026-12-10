# Workshop Accounting — Project Constitution

Version 1.0.0 · Ratified 2026-12-09 · Source spec: `docs/spec/workshop-accounting-mvp-specification.md` v2.1

The constitution holds the non-negotiable rules for every feature in this repository. `sdd-plan` runs a **Constitution Check** against it. `sdd-analyze` treats a conflict with it as **CRITICAL**. `architect-review` and `tech-lead-review` score against it. Change it only with `sdd-constitution`.

## Principles

### I. Architecture mirrors production (NON-NEGOTIABLE)
The MVP reproduces the production desktop-accounting architecture so trainees learn the same component kinds. Every feature uses only the technologies in the table below. A plan that substitutes any of them fails the Constitution Check.

| Layer | Required | Forbidden substitutes |
| --- | --- | --- |
| Process | One Windows **x86** desktop process; native = Win32, managed = x86 | x64, AnyCPU, multiple processes for one session |
| Entry | C# **.NET Framework 4.8** launcher, `[STAThread]` | .NET (Core) 5+, a native exe entry |
| Native UI | **Win32/MFC**, resource-backed dialogs, message-map command routing | Qt, WTL-only, raw Win32 shell without MFC |
| Managed UI | **WinForms** (customers, vendors, invoice list, accounting view) | WPF, MAUI, Avalonia, web views |
| Interop | **C++/CLI** mixed-mode DLL for all native↔managed calls and WinForms navigation | P/Invoke-only or COM-only navigation |
| COM | A COM-visible session-status service with an app-lifetime class factory, called from a native command | Registry-only fakes, direct calls in place of activation |
| Native data | **COM ADO** over **32-bit psqlODBC** through the keyed-record adapter | libpq, raw ODBC API, native ORMs |
| Managed data | **Npgsql** with parameterised SQL | EF/EF Core, string-concatenated SQL |
| Posting | A separate **native posting DLL** owns the whole transaction | Posting from managed code or from a dialog |
| Database | **PostgreSQL 18**: one catalog DB and one DB per company; shared SQL migrations | SQLite, one shared DB with a company column |
| Build | **MSBuild**, toolset **v142**, `Debug|x86` and `Release|x86`, PDBs in both | CMake, dotnet-CLI-only builds |

### II. Specification first
Work starts from the GitHub issue and the spec. Every change traces to a requirement ID (CO-, MD-, IN-, AC-) or an acceptance test (T01–T10). A feature has `spec.md`, `plan.md`, and `tasks.md` before any product code changes.

### III. Test first (NON-NEGOTIABLE)
Write a failing test before the code that makes it pass. Every task carries a `test-impact` tag. Verification runs between implement batches. Tests use real PostgreSQL databases for data paths and real launcher processes for UI paths.

### IV. One owner per file
Each ticket owns the paths in its **File ownership** section. A feature edits only its owned paths. A change to another ticket's contract goes through a `contract-change` issue. Parallel features never edit the same file.

### V. Exact money, explicit dates, deterministic data
Money is exact decimal with two places, in USD. Native code uses the `Money` type, never `double`. Dates have no time-zone shift. Test fixtures use only the spec's fictional data (ALDER, BIRCH, C100, V200, P300, SI-1001).

### VI. Session safety
Company data is reachable only in session state **Ready** and only with a valid session token. Every boundary call that touches company data validates the token first. Close and switch release every resource that the session acquired.

### VII. Originality
All code, schema, text, account codes, artwork, and fixtures are written for this repository. Copy nothing from any commercial accounting product or its training material. Record the source of every third-party package in `docs/provenance.md`.

### VIII. Observable evidence
Every feature leaves evidence that a reviewer can check without the author: test output, logs, and debugger checkpoints in `docs/evidence/<KEY>/`, plus a traceability file in `docs/traceability/<KEY>.md`.

### IX. Simplicity
Build only what the spec and the ticket ask for. Defer anything in the spec's *Release scope* exclusions. Prefer one clear mechanism over configurable frameworks.

## Quality gates

| Gate | Requirement |
| --- | --- |
| Build | `build/build.ps1 -Configuration Debug` and `-Configuration Release` succeed with no new warnings |
| Tests | Every `test-impact` scope touched by the feature passes |
| Ownership | `.agent/workflow/scripts/Test-OwnedPaths.ps1` reports no edit outside owned paths |
| Evidence | Evidence and traceability files exist for the feature key |
| Review | `tech-lead-review` verdict is `merge_ready` or `merge_ready_with_gaps` with gaps fixed |

## Governance
- The constitution overrides every other convention in `.agent/`.
- Amend through `sdd-constitution`. Bump the version: MAJOR for a removed or redefined principle, MINOR for a new principle or section, PATCH for wording.
- Every plan's Constitution Check cites the principles by number.
