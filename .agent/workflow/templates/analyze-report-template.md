# Specification Analysis Report: [FEATURE NAME]

**Ticket**: [WSA-nn] | **Date**: [YYYY-MM-DD] | **Path**: `FEATURE_DIR/reviews/analyze-[YYYY-MM-DD].md`
**Artifacts**: spec.md ([sha12]), plan.md ([sha12]), tasks.md ([sha12]), acceptance-tests.md ([sha12])

<!--
Findings that tasks.md or acceptance-tests.md settle are fixed in the same pass. Max 50 findings, overflow summarized. IDs = category letter + number, stable across reruns.
Categories:
  A Duplication · B Ambiguity · C Underspecification · D Constitution alignment · E Coverage gaps · F Inconsistency
  G Ownership (task or plan path outside workflow.json → owned_paths without a contract-change issue)
  H Architecture conformance (any forbidden substitute from the constitution's conformance table)
Severity: CRITICAL (constitution MUST, any H finding, missing core artifact, P1 requirement with zero tasks, G without contract-change)
          HIGH (conflicting/duplicate requirement, untestable AC, missing test-impact tag on a P1 task)
          MEDIUM (terminology drift, missing NFR coverage, underspecified edge case) · LOW (wording)
-->

## Findings

| ID | Category | Severity | Location(s) | Summary | Outcome |
| --- | --- | --- | --- | --- | --- |
| E1 | Coverage | HIGH | tasks.md Phase 3 | […] | fixed: T014 added |
| H1 | Architecture conformance | CRITICAL | plan.md §Layer Map | […] | needs decision |

## Needs a decision

- [none | finding id — file and section — the exact change proposed]

## Coverage Summary

| Requirement key | Has task? | Task ids | Scenario ids | Notes |
| --- | --- | --- | --- | --- |
| FR-001 | yes | T005, T007 | US1-AC1 | |

## Constitution Alignment Issues

- [none | list]

## Ownership Issues

- [none | path — task — owning ticket]

## Unmapped Tasks

- [none | task id — reason]

## Metrics

- Total requirements: [n]
- Total tasks: [n]
- Coverage (requirements with ≥1 task): [n%]
- Scenario coverage (P1 scenarios with a test task): [n%]
- Ambiguity count: [n]
- Duplication count: [n]
- Critical issues: [n]

## Next Actions

- [CRITICAL left → the operator decides on the changes under "Needs a decision" before implementation starts.]
- [Only LOW/MEDIUM → may proceed; suggestions: …]
