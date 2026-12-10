# Review report shapes

All reports live in `FEATURE_DIR/reviews/`. Findings tables use the same columns everywhere, so gates can merge them. A HIGH finding without an Owner blocks GO. When unsure, the reviewer picks the more negative verdict.

## Common header

```markdown
# [Report title]: [FEATURE NAME]

| Field | Value |
| --- | --- |
| Ticket | WSA-[nn] (#[issue]) |
| Artifact | `[spec.md | plan.md | diff base...HEAD]` |
| Revision | [sha256 or diff revision] ([revision_method: sha256 | git-diff]) |
| Gate id | [gate]-[YYYYMMDD]-[n] |
| Date | [YYYY-MM-DD] |
| Verdict | [verdict] |
```

## Findings table (all reports)

```markdown
| ID | Severity | Lens | Location | Summary | Owner | Recommendation |
| --- | --- | --- | --- | --- | --- | --- |
```

## Product review — `product-review-[YYYY-MM-DD].md`
Verdict `ready | ready_with_gaps | not_ready` · IDs `PRD###` (max 40)
Sections: Executive Summary · Rubric Scorecard (PV, UJ, SB, RQ, SC, RA, RR) · Findings · Strengths · Blockers · Recommended spec edits

## QA review — `qa-review-[YYYY-MM-DD].md`
Verdict `testable | testable_with_gaps | not_testable` · IDs `QA###` (max 40)
Sections: Executive Summary · Rubric Scorecard (TB, AC, TR, EB, DV, NF, RG) · Scenario Coverage Matrix · Findings · Untestable requirements · Suggested acceptance scenarios (Gherkin, `US<n>-AC<m>`) · Regression notes

```markdown
| Capability / FR | Primary | Alternate | Exception | Recovery | NFR |
| --- | --- | --- | --- | --- | --- |
| FR-001 | Covered | Partial | Missing | N/A | Covered |
```

## Spec review gate — `spec-review-gate-[YYYY-MM-DD].md`
Extra header rows: Prior gate id · Stale prior gate (yes/no)
Sections:
- Verdicts table: `| Lens | Verdict | CRITICAL | HIGH | Report |` (Product, QA)
- Combined gate: `GO | GO WITH GAPS | NO-GO`, and which merge rule applied
- Stale gate notice · Shared blockers · Product-only (top 5) · QA-only (top 5)
- Override · Calibration
- Next: fix blockers → sdd-clarify → re-run review → plan only on a valid GO

## Customer review gate — `customer-review-gate-[YYYY-MM-DD].md`
Extra header rows: Gate context (`customer_review_spec | customer_review_ux`) · Policy (`both | success-review | support-review`) · UX run id (ux only)
Sections: Verdicts table (Success, Support) · Combined gate · Stale gate notice · Shared blockers · Success-only (top 5) · Support-only (top 5) · Override

## Architect review — `architect-review-[YYYY-MM-DD].md`
Verdict `approved | approved_with_gaps | rejected` · IDs `ARC###`
Sections: Executive Summary · Rubric Scorecard (AR1–AR6 + layer extensions) · Architecture conformance table (row → plan evidence → pass/fail) · Findings · Decisions validated · Blockers

## Tech lead review — `tech-lead-review-[YYYY-MM-DD].md`
Verdict `merge_ready | merge_ready_with_gaps | not_merge_ready` · IDs `TLD###`
Sections: Executive Summary · Diff summary (`git diff --stat`) · Rubric Scorecard (TL1–TL6, C1–C6 + layer extensions) · Findings · Verify evidence · Ownership check (`Test-OwnedPaths.ps1` output) · Blockers

```markdown
### Verify evidence
- build Debug|x86: pass | fail | not_run — `[command]`
- build Release|x86: pass | fail | not_run — `[command]`
- tests: pass | fail | not_run — `[command]` — [counts]
- owned paths: ok | violations: [paths]
```

## Success review — `success-review-[YYYY-MM-DD].md`
Verdict `ready | ready_with_gaps | not_ready` · IDs `SUC###`
Sections: Executive Summary · Rubric Scorecard (SU1–SU4) · Findings · Strengths · Trainee-guide impact

## Support review — `support-review-[YYYY-MM-DD].md`
Verdict `supportable | supportable_with_gaps | not_supportable` · IDs `SUP###`
Sections: Executive Summary · Rubric Scorecard (SP1–SP4) · Error/recovery path table · Findings · Strengths · Operational notes (setup, config, logs)

## Override (gate reports only; NO-GO only)

```markdown
## Override
- Approved by: [tech lead | ticket owner] on [YYYY-MM-DD]
- Deferred findings: [IDs] — accepted risk: [text] — follow-up issue: #[n]
```

## Calibration footer (spec review gate)

```markdown
## Calibration
- Time to ready: [n review rounds]
- False GO (issue found after GO): [n]
- False NO-GO (blocker later judged invalid): [n]
- Override used: [yes/no]
```
