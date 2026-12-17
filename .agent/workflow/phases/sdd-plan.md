# sdd-plan

Produce the technical design for one ticket: `plan.md`, `research.md`, `data-model.md`, `contracts/`, and `quickstart.md`.

Pipeline step: `design.plan` (short circuit `design-plan-detect` with `wsa-feature-test-infra-detect`).

## Inputs
| Input | Source |
| --- | --- |
| `FEATURE_DIR`, `WORKTREE`, owned paths, layers, rules | context pack / `workflow.json` |
| spec.md | `FEATURE_DIR/spec.md` (required) |
| Constitution | `.agent/constitution.md` (required; Principle I conformance table) |
| Templates | `plan-template.md`, `research-template.md`, `data-model-template.md`, `quickstart-template.md`, `contracts-README.md` |
| Layer rules | `.agent/rules/<rule>.md` for each name in `workflow.json` → `rules` |
| Verify commands | `.agent/workflow/verify-matrix.md` |

## Outputs
All in `FEATURE_DIR`: `plan.md` (indexed), `research.md`, `data-model.md` (only when data is touched), `contracts/*` (only when a boundary changes), `quickstart.md`.

## Steps
1. Resolve paths. Return `blocked: run sdd-specify` if spec.md is missing.
2. Copy `templates/plan-template.md` to `FEATURE_DIR/plan.md` if it does not exist.
3. Read spec.md (scenarios, FRs, scope, dependencies), the constitution, and the layer rules.
4. Fill **Technical Context**: layers, projects, data path per operation, session dependencies, fault points, test projects. Mark each unknown `NEEDS CLARIFICATION`.
5. Fill **Constitution Check**. For every conformance-table row that the ticket touches, state the technology used and tick it. Cite principles by number (I–IX).
6. A forbidden substitute or an unjustified deviation → stop and return `blocked: constitution` with the row.
7. **Phase 0 — research.md.** For each unknown, dependency, or integration pattern, write `Decision / Rationale / Alternatives considered`. Resolve from the spec, the codebase, and the dependency tickets' merged code. For code under `src/`, query the graph on the context pack's `GRAPH:` line first (`graphify query` / `path` / `explain`, `.agent/rules/graphify.md`), then read the lines it points to; grep the rest of the worktree. Do not dispatch subagents in orchestrator mode.
8. **Phase 1 — design.** Only after research.md resolves every unknown:
   - `data-model.md`: tables, columns, types (exact `numeric(12,2)` for money), keys, constraints, state transitions, which DB (catalog or company).
   - `contracts/`: one file per boundary that changes. Use the boundary's native form: COM IDL or the interface header, C++/CLI bridge header, managed interface (`.cs` signature listing), SQL migration outline, resource-ID allocation. Skip this folder when no boundary changes.
   - `quickstart.md`: prerequisites, setup (`feature-env.ps1`, fixture reset), build and test commands from verify-matrix.md, and validation scenarios that reference spec ids `US<n>-AC<m>`. No implementation code.
9. Fill **Project Structure**. List every file to create or edit, by repo-relative path.
10. Check every listed path against `owned_paths`. A path outside them goes to **Contract changes** with the owning ticket and the change needed.
11. Fill **Verification**: the test projects, filters, and test-impact tags per story; database names from the context pack; UI lock use.
12. Re-evaluate the Constitution Check after design. Record any justified deviation in **Complexity Tracking**.
13. Keep plan.md short: a decision in one line, no repeat of spec text (cite the id), no code beyond a signature. `New-WaveBrief.ps1` copies the sections that name a wave's files into that wave's brief, so give each component its own `###` section with its file paths.
14. Run `Update-ArtifactIndex.ps1 -Path FEATURE_DIR/plan.md`.

## Design rules
- Native writes go through COM ADO/psqlODBC. Managed reads and writes go through Npgsql. Posting stays in the native posting DLL inside one transaction.
- Every native↔managed call goes through the C++/CLI bridge. Name the bridge function.
- New command and control IDs come from the ticket's pre-allocated range in `res/ids_*.h`.
- State the money, quantity, and date types and the rounding rule for every computed value.
- State the session-state check (Principle VI) for every new entry point that touches company data.

## Orchestrator mode
- Paths come from the context pack. Use absolute paths for file operations and repo-relative paths in documents.
- A `NEEDS CLARIFICATION` that blocks the plan → return `blocked` with the question; the parent asks the user.
- Chat output is the envelope only.

## Standalone mode
Run `pwsh -File .agent/workflow/scripts/Get-FeaturePrerequisites.ps1 -RequireSpec`, then follow the steps.

## Return envelope
```text
status: pass | blocked
phase_completed: design.plan
critical_gaps: [unresolved unknowns, constitution rows at risk, contract changes needed]
artifacts_touched: [plan.md, research.md, data-model.md, contracts/…, quickstart.md]
contract_changes: <n>
```

## Next
`wsa-feature-test-infra-detect` (same short circuit), then `design.architect_review`.

## Never
- Never write tasks or code in plan.md.
- Never plan an edit outside `owned_paths` without a contract-change entry.
- Never propose a forbidden substitute, even as an alternative "for later".
