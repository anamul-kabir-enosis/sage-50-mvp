# Specification Quality Checklist: [FEATURE NAME]

**Purpose**: Validate spec completeness and quality before plan
**Created**: [YYYY-MM-DD] | **Feature**: `FEATURE_DIR/spec.md` | **Ticket**: [WSA-nn]

<!-- Written by sdd-specify to FEATURE_DIR/checklists/requirements.md. sdd-clarify toggles only the checkbox markers. -->

## Content Quality

- [ ] No implementation details beyond what the constitution fixes (no file-by-file steps, no code)
- [ ] Focused on trainee/instructor/debugger value and the workflow being taught
- [ ] Readable by a reviewer who has not seen the codebase
- [ ] All mandatory sections completed (Overview, User Scenarios, Requirements, Success Criteria, Scope, Verification)

## Requirement Completeness

- [ ] No [NEEDS CLARIFICATION] markers remain on P1 stories, and at most 3 in total
- [ ] Every requirement is testable and unambiguous
- [ ] Every MVP spec id named by the issue maps to at least one FR or scenario
- [ ] Success criteria are measurable and technology-agnostic
- [ ] Every P1 story has Gherkin scenarios with `US<n>-AC<m>` ids
- [ ] Edge cases with observable outcomes are also scenarios
- [ ] Failure scenarios state what is not changed
- [ ] Scope is bounded, and out-of-scope items name the owning WSA ticket
- [ ] Dependencies on other tickets' contracts and the assumptions are listed

## Data and Exactness

- [ ] Money, quantities and dates use exact values from the reference data (two decimals, ISO dates)
- [ ] Catalog DB vs company DB is stated for every entity
- [ ] Session behaviour is specified (company open/close/switch while the feature is in use)

## Feature Readiness

- [ ] Every functional requirement has acceptance coverage
- [ ] Verification (test-impact tags) is named per story
- [ ] The feature meets the issue's acceptance criteria
- [ ] No content copied from Sage documentation or screens (Principle VII)

## Notes

- Items left unchecked after 3 validation iterations are explained here.
