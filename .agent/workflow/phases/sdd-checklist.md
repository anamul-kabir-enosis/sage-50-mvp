# sdd-checklist

Write a domain checklist that tests the quality of the requirements ("unit tests for English"), not the behaviour of the code.

Not a pipeline step. Run on request. `sdd-implement` refuses to start while any `checklists/*.md` item is unchecked, unless the user overrides.

## Inputs
- `FEATURE_DIR` and `AVAILABLE_DOCS` from `Get-FeaturePrerequisites.ps1`.
- `$ARGUMENTS`: the domain and focus, for example `posting`, `session`, `ui`, `data`, `security`.
- spec.md (required), plan.md and tasks.md when present, `.agent/constitution.md`.
- Template: `.agent/workflow/templates/checklist-template.md`.

## Output
`FEATURE_DIR/checklists/<domain>.md`.
- A new file starts at `CHK001`.
- An existing file is appended, continuing from its last `CHK` id. Never delete or replace items.

## Steps
1. Run `pwsh -File .agent/workflow/scripts/Get-FeaturePrerequisites.ps1 -RequireSpec`.
2. Derive up to 3 clarifying questions from the request and the spec signals:
   - Signals: domain keywords, risk words (posting, rollback, session, money), stakeholder hints, deliverables.
   - Cluster into at most 4 focus areas. Find missing dimensions: scope breadth, depth, risk emphasis, exclusions, measurable criteria.
   - Present options as `| Option | Candidate | Why It Matters |` with A–E at most. Label the questions Q1–Q3.
   - Ask up to 2 follow-ups (Q4, Q5) only when two or more scenario classes stay unclear.
   - No interaction possible → defaults: depth Standard; audience Reviewer; focus the top 2 clusters.
3. Combine the request and answers into a theme, must-have items, and focus categories.
4. Read only the spec, plan, and tasks sections that the focus needs.
5. Generate items in these categories: Requirement Completeness, Requirement Clarity, Requirement Consistency, Acceptance Criteria Quality, Scenario Coverage, Edge Case Coverage, Non-Functional Requirements, Dependencies & Assumptions, Ambiguities & Conflicts.
6. Write each item as a question about the requirement, with a quality dimension and a reference:
   ```text
   - [ ] CHK007 - Is the rounding rule for invoice line totals specified for every computed amount? [Clarity, Spec §FR-004]
   ```
   - At least 80% of items cite `Spec §…`, `Plan §…`, or a marker: `[Gap]`, `[Ambiguity]`, `[Conflict]`, `[Assumption]`, `[Dependency]`, `[Traceability]`, `[Edge Case]`, `[Exception Flow]`.
   - Cover the scenario classes Primary, Alternate, Exception, Recovery, and Non-Functional. Add rollback items when state changes (posting, session switch).
   - Soft cap 40 items. Merge near-duplicates. Combine more than 5 low-impact edge cases into one item.
7. Structure the file from the template: H1 title, purpose, created date, `##` category sections, `CHK` ids increasing across the file.

## Item patterns
- Required forms: "Are [requirement type] defined for [scenario]?", "Is [vague term] quantified?", "Are requirements consistent between [A] and [B]?", "Can [requirement] be objectively verified?", "Does the spec define [missing aspect]?".
- Prohibited: items that start with Verify, Test, Confirm, or Check followed by a behaviour; references to clicking, rendering, or executing code; test plans; implementation details.

## Output format
```text
Checklist: FEATURE_DIR/checklists/<domain>.md (created | appended)
Items: <n> (CHK0xx..CHK0yy)
Focus: <areas> | Depth: <level> | Audience: <who>
Must-haves covered: <list>
```

## Return envelope (when dispatched)
```text
status: pass
phase_completed: none (on-demand)
critical_gaps: []
artifacts_touched: [FEATURE_DIR/checklists/<domain>.md]
```

## Never
- Never check off items yourself; the spec author resolves them.
- Never write items that test code behaviour.
