# sdd-constitution

Amend `.agent/constitution.md` with a semantic version bump and propagate the change to the workflow files that depend on it.

Not a pipeline step. Run on request only. A constitution change makes every passed gate that cites it stale.

## Inputs
- The amendment from the user: principle to add, change, or remove, and the reason.
- `.agent/constitution.md` (current version, ratification date).
- Files that depend on it (see Propagation).

## Output
- Updated `.agent/constitution.md` with a Sync Impact Report as an HTML comment at the top.
- Edits in dependent files, or a list of files flagged for update.

## Steps
1. Read the constitution. Note the version line, principles I–IX, the conformance table, quality gates, and governance.
2. Restate the amendment in one sentence. If it is ambiguous, ask one question and stop.
3. Choose the version bump:
   - MAJOR: a principle removed or redefined; a conformance-table row changed or a forbidden substitute allowed.
   - MINOR: a new principle, section, or table row; a material expansion of guidance.
   - PATCH: wording, typos, clarifications with no rule change.
   - Unsure → propose the bump with reasons and wait for confirmation.
4. Draft the change:
   - Each principle has a name line, its non-negotiable rules (MUST/SHOULD), and a short rationale.
   - Keep heading levels. One blank line between blocks. No trailing spaces.
   - Missing information → `TODO(<FIELD>): <what is missing>`.
5. Update the version line: new version, original ratification date, `Last amended` = today (ISO date).
6. Prepend the Sync Impact Report:
   ```html
   <!--
   Sync Impact Report
   Version: 1.0.0 -> 1.1.0 (MINOR: <reason>)
   Modified principles: <old name -> new name>
   Added sections: <list> | Removed sections: <list>
   Files updated: ✅ <path> | Files flagged: ⚠ <path> (<what>)
   Follow-ups: <TODOs>
   -->
   ```
7. Propagate (see below). Edit our files directly when the change is mechanical. Otherwise flag them in the report.
8. Validate: no unexplained `[PLACEHOLDER]` or `TODO`; the version line matches the report; dates are ISO; every principle is declarative and testable.
9. Report the new version, the reason, the files updated and flagged, and a suggested commit message: `docs: amend constitution to vX.Y.Z (<summary>)`.

## Propagation
| File | Check |
| --- | --- |
| `.agent/workflow/templates/plan-template.md` | Constitution Check rows match the principles and the conformance table |
| `.agent/workflow/templates/spec-template.md` | Mandatory sections still match the principles (evidence, traceability) |
| `.agent/workflow/templates/tasks-template.md` | Principle-driven task types (evidence, traceability, test-first) |
| `.agent/workflow/rubrics.md` | Criteria that cite principles; AR1, P2, C4 |
| `.agent/agents/architect-review.md`, `tech-lead-review.md` | Conformance checks and forbidden substitutes |
| `.agent/rules/*.md` | Layer conventions that restate a principle |
| `.agent/workflow/phases/sdd-analyze.md` | Passes D and H |

## After the amendment
- The constitution is not a tracked revision artifact, so `Sync-WorkflowRevisions.ps1` does not mark gates stale. List the active features (`specs/wsa-*`) that passed `spec_review` or `architect_review`, and recommend a `force` re-review for each.
- Do not commit. The user decides.

## Never
- Never weaken a NON-NEGOTIABLE principle without a MAJOR bump and explicit user approval.
- Never change the conformance table to fit a feature's plan.
