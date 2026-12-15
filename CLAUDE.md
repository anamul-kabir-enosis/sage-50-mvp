# Workshop Accounting MVP — agent instructions

The shared conventions live in `.agent/`. Setup is in [.agent/README.md](.agent/README.md); run `pwsh -File .agent/setup-links.ps1` once per clone and worktree. Edit only the files under `.agent/`.

Architecture is fixed by [.agent/constitution.md](.agent/constitution.md) (Principle I). It is an x86 Windows desktop app:
- .NET Framework 4.8 STA launcher and WinForms;
- C++/CLI mixed-mode bridge;
- Win32/MFC shell and dialogs;
- native posting DLL;
- COM session-status service;
- COM ADO over 32-bit psqlODBC, and Npgsql;
- PostgreSQL 18;
- MSBuild v142 (Debug|x86, Release|x86).

Never substitute a technology listed as forbidden in the conformance table.

## Always-on conventions
@.agent/rules/agent-behavior.md
@.agent/rules/file-ownership.md
@.agent/rules/no-commit-workflow-artifacts.md
@.agent/rules/graphify.md

## Situational conventions
Read the matching file before you touch that area.

| Topic | File | Applies to |
| --- | --- | --- |
| Native C++ | `.agent/rules/native-cpp-conventions.md` | `src/native/**`, `tests/native/**` |
| MFC | `.agent/rules/mfc-conventions.md` | `src/native/Workshop.Shell/**`, `src/native/Workshop.Tasks/**`, `res/**` |
| C++/CLI bridge | `.agent/rules/cppcli-bridge-conventions.md` | `src/bridge/**` |
| COM / ADO | `.agent/rules/com-ado-conventions.md` | native data access, posting, `Workshop.ComServices` |
| C# / WinForms | `.agent/rules/csharp-winforms-conventions.md` | `src/managed/**`, `tests/managed/**` |
| SQL / Npgsql | `.agent/rules/sql-npgsql-conventions.md` | `db/**`, `Workshop.Data` |
| Tests | `.agent/rules/test-conventions.md` | `tests/**` |
| Branch / commit / PR | `.agent/rules/feature-branch-format.md`, `commit-message-format.md`, `pr-description-format.md` | git and GitHub work |
| Skills | `.agent/rules/skill-shape.md` | `.agent/skills/**` |

## Workflow
- To take one ticket to a PR: `/wsa-feature #<issue>`. The orchestrator is [.agent/workflow/wsa-feature-run.md](.agent/workflow/wsa-feature-run.md).
- Phase skills `/sdd-*` replace SpecKit. Tickets can run in parallel, one session per ticket ([.agent/workflow/parallel-features.md](.agent/workflow/parallel-features.md)).
- Build: `pwsh -File build/build.ps1 -Configuration Debug|Release [-Test] [-Integration] [-Filter <expr>]`.

## Architecture conformance
Every ticket uses only the required technology of each layer. A plan or change that uses a forbidden substitute fails review.

Source: `.agent/constitution.md` v1.0.0, Principle I table, copied verbatim at commit e9a4e7d.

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

**Issue #2 additions** (stricter than Principle I; none conflicts with it):
- Npgsql is pinned to one version and is netstandard2.0-compatible.
- Dapper must not replace parameterised Npgsql commands; a thin helper is fine.
- v143-only toolset features are forbidden.
- Skipping COM is forbidden.
- ODBC without ADO is forbidden.
- MSBuild builds both configurations from the command line and from Visual Studio.

On conflict, `.agent/constitution.md` wins.

## File ownership
- A ticket edits only the paths that its GitHub issue lists as owned (*File ownership* → **Owns**). Every other path is read-only to it. Details: [.agent/rules/file-ownership.md](.agent/rules/file-ownership.md).
- A ticket that needs a change to a path it does not own does not edit that path. It opens a `contract-change` issue that names the owning ticket, the file and the change, then stubs the change behind an adapter inside its owned paths or stops.
- WSA-01 owns `CLAUDE.md`. A later ticket appends only under its own `### WSA-nn` heading in *Ticket-specific additions*, and its issue lists `CLAUDE.md` (block `### WSA-nn`) as an append-only owned path.
- A ticket may add source files to a project it owns; a new project or a project reference needs a `contract-change` issue.
- The setup line "Edit only the files under `.agent/`" means: edit the convention sources under `.agent/`, never the `.claude/` links into them. It does not forbid a ticket's owned product files.

## Originality
- No text, artwork, names, account numbers or code may come from any commercial accounting product or its training material. Everything is written for this repository.
- All fixtures are the spec's fictional data: ALDER, BIRCH, C100, V200, P300, SI-1001.
- Record the source of every third-party package in `docs/provenance.md`.

## Definition of Done
1. The build is clean (warnings-as-errors where configured).
2. The ticket's tests pass.
3. There are no edits outside owned paths.
4. Traceability and evidence are present.
5. The provenance statement is in the PR.
6. The debugger checkpoints are documented where the ticket asks for them.

## Evidence and traceability
- Evidence (test output, logs, debugger checkpoints) goes to `docs/evidence/WSA-nn/`.
- Traceability goes to `docs/traceability/WSA-nn.md`: one row per scenario or requirement, with its test and evidence file.

## Build and test commands
`build/build.ps1` arrives with WSA-02. Until then each command below is a placeholder, and so is the `Build:` line under *Workflow*. Test tags and filters: [.agent/workflow/verify-matrix.md](.agent/workflow/verify-matrix.md).
- Debug build: `pwsh -File build/build.ps1 -Configuration Debug` (placeholder until WSA-02).
- Release build: `pwsh -File build/build.ps1 -Configuration Release` (placeholder until WSA-02).
- Unit tests: `pwsh -File build/build.ps1 -Configuration Debug -Test -Filter "<expr>"` (placeholder until WSA-02).
- Integration tests: `pwsh -File build/build.ps1 -Configuration Debug -Test -Integration -Filter "<expr>"` (placeholder until WSA-02).

## Ticket-specific additions
A later ticket appends to `CLAUDE.md` only under its own `### WSA-nn` heading below. Its first addition replaces the `_No additions._` line. It never edits another ticket's block or any section above.

### WSA-02
_No additions._

### WSA-03
_No additions._

### WSA-04
_No additions._

### WSA-05
_No additions._

### WSA-06
_No additions._

### WSA-07
_No additions._

### WSA-08
_No additions._

### WSA-09
_No additions._

### WSA-10
_No additions._

### WSA-11
_No additions._

### WSA-12
_No additions._

### WSA-13
_No additions._

### WSA-14
_No additions._

### WSA-15
_No additions._

### WSA-16
_No additions._

### WSA-17
_No additions._

### WSA-18
_No additions._

### WSA-19
_No additions._

### WSA-20
_No additions._

### WSA-21
_No additions._
