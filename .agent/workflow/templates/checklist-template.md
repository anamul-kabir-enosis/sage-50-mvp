# [CHECKLIST TYPE] Checklist: [FEATURE NAME]

**Purpose**: [What requirement quality this checklist tests, e.g. posting requirements before plan]
**Created**: [YYYY-MM-DD] | **Feature**: `FEATURE_DIR/spec.md` | **Depth**: [Lightweight | Standard | Formal] | **Audience**: [Author | Reviewer | Instructor]

<!--
"Unit tests for English": items test whether REQUIREMENTS are complete, clear, consistent and measurable.
They never test the implementation. Forbidden openings: "Verify", "Test", "Confirm", "Check" + behaviour, and words such as
click, displays, renders, loads, executes.
Item form: "- [ ] CHK### - <question about the requirement> [<Quality dimension>, Spec §<section or FR id> | Gap | Ambiguity | Conflict | Assumption | Dependency | Edge Case | Exception Flow]"
At least 80% of items carry a spec reference. Soft cap 40 items. IDs continue across appended runs.
File: FEATURE_DIR/checklists/<domain>.md (e.g. posting.md, session.md, ui.md, data.md, security.md).
-->

## Requirement Completeness

- [ ] CHK001 - Are [requirement type] defined for [scenario]? [Completeness, Spec §FR-001]

## Requirement Clarity

- [ ] CHK002 - Is "[vague term]" quantified with a value or rule? [Clarity, Spec §SC-001]

## Requirement Consistency

- [ ] CHK003 - Are requirements consistent between [A] and [B]? [Consistency, Spec §FR-002, §FR-005]

## Acceptance Criteria Quality

- [ ] CHK004 - Can [US1-AC1] be objectively verified with the reference data? [Measurability, Spec §US1]

## Scenario Coverage

- [ ] CHK005 - Are alternate, exception and recovery flows specified for [state change]? [Coverage, Gap]

## Edge Case Coverage

- [ ] CHK006 - Is the behaviour defined when [boundary, e.g. quantity equals on-hand]? [Edge Case, Spec §Edge Cases]

## Non-Functional Requirements

- [ ] CHK007 - Are exactness rules for money and dates specified for [operation]? [NFR, Constitution V]

## Dependencies & Assumptions

- [ ] CHK008 - Is the dependency on [WSA-nn contract] documented with its version? [Dependency, Spec §Dependencies]

## Ambiguities & Conflicts

- [ ] CHK009 - Does the spec resolve [conflict between …]? [Conflict]

## Notes

- Check items off as `[x]` when the spec satisfies them. sdd-implement stops on any unchecked item unless the human says to proceed.
