# Implementation Plan: [FEATURE NAME]

**Ticket**: [WSA-nn] | **Branch**: `wsa-[nn]-[short-name]` | **Date**: [YYYY-MM-DD]
**Spec**: `FEATURE_DIR/spec.md` | **Profile**: [profile] | **Layers**: [layers] | **Risk tier**: [tier]

<!--
Phase 0 writes research.md and resolves every NEEDS CLARIFICATION.
Phase 1 writes data-model.md, contracts/, quickstart.md.
Re-run the Constitution Check after Phase 1. Unjustified violations are an ERROR (return blocked).
Paths in this document are repo-relative.
-->

## Summary

[Primary requirement from spec.md, plus the technical approach in 2–4 sentences.]

## Technical Context

<!-- Fixed by .agent/constitution.md. Change only the rows this ticket refines; mark unknowns "NEEDS CLARIFICATION". -->
| Item | Value |
| --- | --- |
| Process / platform | One Windows x86 desktop process |
| Languages | C++ (v142, MFC), C++/CLI, C# (.NET Framework 4.8) |
| Native UI | Win32/MFC, resource dialogs, message-map command routing |
| Managed UI | WinForms |
| Interop | C++/CLI mixed-mode bridge (`src/bridge/Workshop.Bridge`) |
| COM | Session-status service, app-lifetime class factory |
| Native data | COM ADO over 32-bit psqlODBC (keyed-record adapter) |
| Managed data | Npgsql, parameterised SQL |
| Database | PostgreSQL 18 — catalog DB + one DB per company |
| Build | MSBuild v142, Debug\|x86 and Release\|x86, PDBs in both |
| Tests | NUnit 3 (x86), MS C++ unit tests (vstest), FlaUI UIA3 |
| Feature-specific unknowns | [NEEDS CLARIFICATION: …] |

## Constitution Check

### Architecture conformance (Principle I)
<!-- Tick each row the ticket touches. Untouched rows: write "not touched". A forbidden substitute is always CRITICAL. -->
- [ ] Process: one x86 process (no x64, AnyCPU, extra processes)
- [ ] Entry: .NET Framework 4.8 `[STAThread]` launcher
- [ ] Native UI: MFC resource dialogs and message maps
- [ ] Managed UI: WinForms only
- [ ] Interop: every native↔managed call goes through the C++/CLI bridge
- [ ] COM: session-status service activated through its class factory
- [ ] Native data: COM ADO over 32-bit psqlODBC
- [ ] Managed data: Npgsql, parameterised SQL (no EF, no concatenation)
- [ ] Posting: the native posting DLL owns the whole transaction
- [ ] Database: PostgreSQL 18, catalog + per-company DBs, shared migrations
- [ ] Build: MSBuild v142, Debug|x86 and Release|x86

### Principles
| Principle | Status | Note |
| --- | --- | --- |
| I. Architecture mirrors production | [pass/fail] | |
| II. Specification first | | |
| III. Test first | | |
| IV. One owner per file | | |
| V. Exact money, explicit dates, deterministic data | | |
| VI. Session safety | | |
| VII. Originality | | |
| VIII. Observable evidence | | |
| IX. Simplicity | | |

## Layer Map

| Operation | Layer(s) | Data path | Transaction owner |
| --- | --- | --- | --- |
| [e.g. Save item] | [MFC dialog → native data] | [COM ADO / psqlODBC → company DB] | [native data adapter] |
| [e.g. List customers] | [WinForms → Npgsql] | [Npgsql → company DB] | [n/a, read-only] |
| [e.g. Post invoice] | [WinForms → bridge → posting DLL] | [COM ADO → company DB] | [posting DLL] |

## Project Structure

### Documentation (this feature)
```text
specs/wsa-[nn]-[short-name]/
├── spec.md  plan.md  research.md  data-model.md  quickstart.md
├── contracts/  checklists/  reviews/
├── test-profile.md  acceptance-tests.md  tasks.md
└── workflow.json  workflow-state.json  context-pack.md  feature-env.ps1
```

### Source code (repository root)
<!-- Every file must be inside workflow.json → owned_paths, or name the contract-change issue. -->
| Path | Action | Ownership |
| --- | --- | --- |
| `[src/native/Workshop.Shell/…]` | create / edit | owned |
| `[src/bridge/Workshop.Bridge/Bridge….cpp]` | edit | owned |
| `[src/managed/Workshop.Data/…]` | create | owned |
| `[res/ids_….h]` | edit (pre-allocated range [n–m]) | owned |
| `[file owned by WSA-xx]` | edit | contract-change #[n] |
| `[tests/…]` | create | owned |

## Transactions, Money and Dates

- **Write paths**: [each write, its transaction boundary, commit/rollback owner]
- **Money**: [`decimal`/`Money` in managed, fixed-point type in native, `numeric(19,4)` in PG; rounding rule and where it is applied]
- **Quantities**: [type, precision, negative-stock rule]
- **Dates**: [ISO, fiscal/due-date rules, time zone or "date-only"]
- **Session safety**: [what happens on company switch or close while this feature is open]

## Verification

<!-- Commands from .agent/workflow/verify-matrix.md. Dot-source FEATURE_DIR/feature-env.ps1 first. -->
| Tag | Command | Scope |
| --- | --- | --- |
| [unit-native] | `pwsh -File build/build.ps1 -Configuration Debug -Test -Filter "[TestClass]"` | [US1-AC1..AC3] |
| [integration-db] | `pwsh -File build/build.ps1 -Configuration Debug -Test -Integration -Filter "TestCategory=Integration&FullyQualifiedName~[Area]"` | […] |
| [ui-automation] | `Invoke-UiLock.ps1 -Owner [WSA-nn] -Command '… -Filter "TestCategory=UI&FullyQualifiedName~[Area]"'` | […] |

Databases: `$env:WSA_CATALOG_DB`, test DBs prefixed `$env:WSA_TEST_DB_PREFIX` (from `feature-env.ps1`).

## Complexity Tracking

<!-- Fill only when the Constitution Check has a justified deviation. -->
| Deviation | Why needed | Simpler alternative rejected because |
| --- | --- | --- |
| | | |

<!-- "## Index" is generated by Update-ArtifactIndex.ps1. -->
