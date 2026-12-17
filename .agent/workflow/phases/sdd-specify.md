# sdd-specify

Turn one GitHub ticket into `spec.md` and a spec-quality checklist. The spec states WHAT and WHY only, never HOW.

Pipeline step: `discovery.specify` (short circuit `discovery-write` with `sdd-clarify`, unless the run uses grilling).

## Purpose
- Produce a testable spec from the ticket issue body, the MVP spec sections it cites, and the ticket's owned paths.
- Leave at most 3 `[NEEDS CLARIFICATION]` markers for `sdd-clarify`.

## Inputs
| Input | Source |
| --- | --- |
| `FEATURE_DIR`, `TICKET_KEY`, `ISSUE` | context-pack.md (orchestrator) or `Get-FeaturePrerequisites.ps1 -PathsOnly` (standalone) |
| Ticket body | `gh issue view <ISSUE> --repo <config.json github_repo> --json title,body` |
| MVP spec sections | The ids the issue cites (CO-, MD-, IN-, AC-, T01–T10). Read only those sections of the MVP spec (`docs/spec/workshop-accounting-mvp-specification.md`; fall back to `../Docs/workshop-accounting-mvp-specification.md`). |
| Settled decisions | `FEATURE_DIR/decisions.md`, when the grilling round ran |
| Owned paths, layers, `ui_surface` | `FEATURE_DIR/workflow.json` |
| Template | `.agent/workflow/templates/spec-template.md`, `requirements-checklist-template.md` |
| Rules | `.agent/constitution.md`, `.agent/workflow/gherkin-conventions.md` |

## Outputs
- `FEATURE_DIR/spec.md`, with a generated `## Index`.
- `FEATURE_DIR/checklists/requirements.md`.

## Steps
1. Resolve paths. Stop with `blocked: no FEATURE_DIR — run intake` if `workflow.json` is missing.
2. Read the issue body. Extract: goal, requirement ids, acceptance criteria, owned paths, "Out of scope", dependencies (`Depends on`).
3. Read the cited MVP spec sections with progressive reads (heading grep, then line range).
4. Copy `spec-template.md` to `FEATURE_DIR/spec.md` if `spec.md` does not exist. Keep its section order and headings.
5. Fill the header: ticket key, issue number, branch, layers, MVP spec version. When decisions.md exists, copy each decision into `## Clarifications` as `- D<n>: <decision>` and apply it. Do not reopen it.
6. Write **User Scenarios & Testing**:
   - One user story per independent trainee outcome, prioritized P1..P3.
   - One ```` ```gherkin ```` block per story. Scenario ids `US<n>-AC<m>`.
   - Map every ticket acceptance criterion and every cited T-test to at least one scenario. Put the T-id in the scenario title.
   - Edge cases with an observable outcome become scenarios too.
   - No user flow derivable → return `blocked: cannot determine user scenarios`.
7. Write **Functional Requirements** `FR-001..`. Each is testable and cites its MVP spec id in brackets, for example `[IN-03]`.
8. Write **Success Criteria** `SC-001..`: measurable, technology-agnostic, observable by a trainee or reviewer.
9. Write **Key Entities** only when the ticket touches data. Name records and fields as the MVP spec names them.
10. Write **Scope**: In scope; Out of scope (name neighbouring tickets by `WSA-nn`); Dependencies (tickets and contracts consumed).
11. Write **Verification**: per story, the expected test-impact tags from `verify-matrix.md`.
12. Write **Assumptions** for every informed guess.
13. Mark `[NEEDS CLARIFICATION: <question>]` only when all of these hold: the choice changes scope or behaviour, it has several reasonable answers, and the MVP spec gives no default. Keep at most 3 markers. Priority: scope > data integrity/session safety > trainee UX > technical.
14. Create `checklists/requirements.md` from `requirements-checklist-template.md`. Evaluate each item pass/fail against the spec.
15. Fix non-clarification failures in the spec. Re-validate. Stop after 3 iterations and record the remaining failures in the checklist `## Notes`.
16. Run `pwsh -File .agent/workflow/scripts/Update-ArtifactIndex.ps1 -Path FEATURE_DIR/spec.md`. When it prints `OVER LIMIT`, shorten the spec and run it again (see Size). When it still does not fit, return `pass` with `critical_gaps: spec over the size limit`.

## Size
Every later worker pays for each line of the spec. The limit is `config.json` → `artifact_limits_kb` (32 KB).
- State each rule once. A scenario, an FR and an edge case that say the same thing are one scenario and one FR that cites it.
- One scenario per behaviour. Use a `Scenario Outline` with an examples table for variants of the same behaviour.
- No design detail, no rationale longer than one sentence, no copy of MVP spec text: cite the id.
- A ticket that does not fit is too large: name the split you would make in `critical_gaps`.

## Reasonable defaults (do not ask)
- Error handling: a trainee-readable message that names the record and the fix.
- Performance: interactive actions finish within 2 seconds on the reference fixture data.
- Data retention, auth, and logging: as the MVP spec and constitution define them.

## Clarification question format
Present all remaining markers at once (Q1..Q3), then stop.

```markdown
## Question [N]: [Topic]
**Context**: [Quote the spec section]
**What we need to know**: [The marker question]
**Suggested Answers**:
| Option | Answer | Implications |
| --- | --- | --- |
| A | … | … |
| B | … | … |
| Custom | Provide your own answer | … |
**Your choice**: _[Wait for user response]_
```

After answers ("Q1: A, Q2: Custom - …"), replace the markers and re-run step 14.

## Orchestrator mode
- `FEATURE_DIR` comes from the context pack. Do not create branches, worktrees, or a second specs folder.
- Keep the validation loop in files. Do not paste spec.md into chat.
- **One question round.** When `discovery.clarify` runs in the same unit, do not stop for unresolved markers: go on to `sdd-clarify`, which asks them together with its own questions.
- Without clarify in the unit (grilling ran, or clarify is off), take the recommended default for each marker and record it in `## Assumptions`. Return `blocked`, with the questions in `FEATURE_DIR/.scratchpad/specify-questions.md`, only when no default is safe.

## Standalone mode
- Run `pwsh -File .agent/workflow/scripts/Get-FeaturePrerequisites.ps1 -PathsOnly`.
- If it fails, tell the user to run intake first: `/wsa-feature <#issue>` or `.agent/workflow/scripts/Invoke-Intake.ps1 -Issue <n> -TddMode wave`. Stop.

## Return envelope
```text
status: pass | blocked
phase_completed: discovery.specify
critical_gaps: [unresolved markers or checklist failures]
artifacts_touched: [FEATURE_DIR/spec.md, FEATURE_DIR/checklists/requirements.md]
checklist: <passing>/<total>
questions: <0-3>
```

## Next
`sdd-clarify` (same short circuit), then `discovery.refine_spec` or `discovery.spec_review`.

## Never
- Never write implementation steps, file names, or code in spec.md.
- Never create a git branch or worktree.
- Never leave more than 3 `[NEEDS CLARIFICATION]` markers.
- Never write "N/A" sections; remove optional sections that do not apply.
