# Rubrics

The evaluate-and-refine evaluator and the role agents score against these criteria. Each criterion is `pass | partial | fail` and must cite evidence: a spec section, an FR/AC/T id, a file:line, or command output.

Compose the rubric for one evaluation like this:
1. Start with the **base** section for the artifact (Spec, Plan, Tasks or Code).
2. For each layer in `workflow.json` → `layers`, add that **layer extension** (cross-stack tickets add several).
3. Add the **ui extension** when `ui_surface: true`.

## Verdict rules
- `approved`: every required criterion passes and no `[critical]` item remains.
- `needs_refinement`: one or more required criteria are partial or fail, and the artifact's shape is right.
- `rewrite_required`: wrong artifact shape or scope (for example, the plan describes a different architecture).
- `blocked`: the artifact cannot be judged without a human decision (missing input, a contradiction with the constitution or spec).
- Any constitution MUST violation is `[critical]` ([constitution.md](../constitution.md)). This applies above all to Principle I: a forbidden substitute in the conformance table is always critical.
- When unsure, choose the more negative verdict.

Severity tags in `Required changes` (machine-parsed by `Test-ErProgress.ps1`):
- `[critical]`: wrong, unsafe, violates the constitution, or blocks approval.
- `[important]`: incomplete or misaligned with spec, plan or rules.
- `[minor]`: polish. The loop may exit on minor-only.

## Spec (refine_spec, spec_review context)
| ID | Criterion |
| --- | --- |
| S1 | Scope in and out is explicit. Out of scope names neighbouring tickets by key (`WSA-nn`) instead of restating their work. |
| S2 | User stories have priorities (P1..P3). Every P1 story has Gherkin acceptance scenarios `US<n>-AC<m>`. |
| S3 | Every scenario is testable: concrete fictional data, exact amounts and dates, one behaviour per scenario, no vague adjectives. |
| S4 | Requirements trace to the MVP spec ids (CO-, MD-, IN-, AC-, T-) that the issue names. No issue requirement is dropped. |
| S5 | No implementation cookbook: no file-by-file steps or code. Technology appears only where the constitution fixes it. |
| S6 | Open questions are resolved in `## Clarifications` or deferred in `## Assumptions` with an owner. At most 3 `[NEEDS CLARIFICATION]` markers remain, and none on P1. |
| S7 | Verification is named per story: `unit-native`, `unit-managed`, `integration-db`, `ui-automation`, `acceptance-full`. |

## Plan (refine_plan; plan.md, research.md, data-model.md, contracts/, quickstart.md, test-profile.md)
| ID | Criterion |
| --- | --- |
| P1 | The plan covers the spec scope exactly. No orphan phases and no story without a design. |
| P2 | Constitution Check is filled. Every row of the architecture conformance table that the ticket touches is ticked, and any deviation is justified in Complexity Tracking. |
| P3 | Project structure lists every file to create or edit, and each one is inside `owned_paths` or has a `contract-change` issue named. |
| P4 | Layer boundaries are explicit: which code is native, bridge, or managed, and which data path (COM ADO/psqlODBC vs Npgsql) each operation uses. |
| P5 | Verification commands come from [verify-matrix.md](verify-matrix.md), with the feature's databases (`WSA_CATALOG_DB`, `WSA_TEST_DB_PREFIX`). |
| P6 | test-profile.md status is addressed. A `partial` or `missing` status has a foundational test-infra proposal. |
| P7 | Money, quantity, and date handling (decimal/`Money`, rounding, fiscal dates) and transaction boundaries are stated for every write path. |

## Tasks (refine_tasks)
| ID | Criterion |
| --- | --- |
| T1 | Tasks are organized by user story in priority order, after Setup and Foundational phases. |
| T2 | TDD order follows `tdd_mode`. `wave`: all test tasks of a story, then its implementation tasks. `canonical`: test → implementation pairs. |
| T3 | Every task has exactly one `[test-impact:<tag>]` from the verify matrix. |
| T4 | A foundational test-infra phase is present when test-profile.md status is not `ready`. |
| T5 | Every task has an id `T###`, a story label in story phases, and an exact repo-relative file path inside `owned_paths`. |
| T6 | MVP slice is identifiable. Every P1 scenario id appears in at least one test task. Every scenario id comes from spec.md. |

## Code (refine_code; diff against base branch)
| ID | Criterion |
| --- | --- |
| C1 | `build/build.ps1` succeeds for Debug\|x86 and Release\|x86. Attach fresh output. |
| C2 | Tests for the changed scope pass, at the highest test-impact in tasks.md. Attach the command and result. |
| C3 | P1 acceptance scenarios are implemented and each has a passing test, named in its acceptance-tests.md row, that carries the scenario id. |
| C4 | Layer conventions hold (rules listed in `workflow.json` → `rules`). |
| C5 | No secrets, debug output, commented-out code, or test-only branches without a named fault point. |
| C6 | `Test-OwnedPaths.ps1` passes. Evidence and traceability files for the ticket are updated. |

## Layer extensions
### native-ui (MFC shell, dialogs, task windows)
- NU1: New commands and controls use IDs from the ticket's pre-allocated `res/ids_*.h` range. No reuse and no literals.
- NU2: Dialog data exchange and validation happen in `DoDataExchange`/`OnOK`. Errors are reported with the app's message helper, not raw `AfxMessageBox` strings.
- NU3: Every control that a UI test touches has a stable resource ID that `docs/testing.md` documents.

### native-core / native-data (shared library, posting DLL, COM ADO)
- ND1: Posting runs in one ADO transaction, with explicit commit and rollback on every exit path. Stock never goes negative.
- ND2: COM objects use smart pointers (`_ConnectionPtr`, `_RecordsetPtr`). Each `HRESULT` is checked and turned into the shared error type.
- ND3: Parameterized commands only. No SQL string concatenation with user data.

### bridge (C++/CLI)
- BR1: Managed types do not leak into native headers. `gcroot`/`msclr::auto_gcroot` are used only in `.cpp` or bridge-private headers.
- BR2: Exceptions are translated at the boundary in both directions. No managed exception escapes into MFC message handlers.
- BR3: Native/managed string and decimal marshaling round-trips exactly. A test proves it.

### managed-ui / managed-data (WinForms, Npgsql, COM service)
- MU1: WinForms code runs on the STA UI thread. Long work stays off it but is marshalled back with `Invoke`.
- MU2: Npgsql commands are parameterized and run inside explicit transactions. Connections come from the session context, not ad-hoc connection strings.
- MU3: The COM session-status service keeps its app-lifetime class factory and registration contract.

### database
- DB1: Each schema change is an idempotent, ordered migration, applied to the catalog or company DB as the spec says.
- DB2: Fixtures use only the spec's fictional data and reset cleanly.

### ui extension (ui_surface: true)
- U1: Empty, error, and busy states are specified and implemented for every new window.
- U2: The UI automation scope is named (FlaUI tests and the scenario ids they cover) and runs under the desktop UI lock.

## Role rubrics
### Architect (design.architect_review)
- AR1: The design fits the constitution. Every conformance-table row is honoured, and no forbidden substitute appears.
- AR2: Cross-cutting concerns are identified: session safety, transactions, error translation, and logging.
- AR3: The verification model is feasible on one machine with per-feature databases and the UI lock.
- AR4: No over-engineering for the scope (Principle IX).
- AR5: Layer and ownership boundaries are correct. Edits outside `owned_paths` have contract-change issues.
- AR6: The data path is right: native writes use COM ADO/psqlODBC and managed reads/writes use Npgsql, as the spec assigns.

### Tech lead (release.tech_lead_review)
- TL1: The code structure matches plan.md.
- TL2: Test coverage is adequate for the P1 scenarios and the risky paths (posting, session switch).
- TL3: No regressions or security issues.
- TL4: Merge-ready: fresh Debug and Release builds and scoped tests pass.
- TL5: The code follows the layer conventions rules.
- TL6: Evidence and traceability are present for the ticket (`docs/evidence/WSA-nn/`, `docs/traceability/WSA-nn.md`).

### Success (trainee learning value)
- SU1: The primary trainee journey is clear and matches the Sage-50-style workflow it teaches.
- SU2: P1 delivers visible value in the reference workflow.
- SU3: Acceptance scenarios reflect outcomes a trainee or debugger would observe.
- SU4: Terminology, menus, and messages are consistent with the rest of the MVP and with the trainee guide.

### Support (operability)
- SP1: Error and recovery paths are specified (failed post, lost session, DB unavailable).
- SP2: Messages are actionable and name the record and the fix.
- SP3: Edge cases are unlikely to produce confusing states (half-posted documents, orphaned sessions).
- SP4: Operational impact is noted: setup steps, config, migrations, and logs to collect.
