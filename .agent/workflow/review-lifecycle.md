# Review lifecycle

This page holds the merge rules for the two review gates that combine several agent lenses: the spec review gate (`spec_review`) and the customer review gate (`customer_review_spec`, `customer_review_ux`). The architect and tech-lead gates are single-agent; their verdict is stored directly.

## Roles
| Role | Runs as | Writes |
| --- | --- | --- |
| Product reviewer | `.agent/agents/spec-review-product.md`, isolated subagent | `reviews/product-review-YYYY-MM-DD.md` |
| QA reviewer | `.agent/agents/spec-review-qa.md`, isolated subagent | `reviews/qa-review-YYYY-MM-DD.md` |
| Success reviewer | `.agent/agents/success-review.md` | `reviews/success-review-YYYY-MM-DD.md` |
| Support reviewer | `.agent/agents/support-review.md` | `reviews/support-review-YYYY-MM-DD.md` |
| Spec review gate | `sdd-review-specs` | `reviews/spec-review-gate-YYYY-MM-DD.md` |
| Customer review gate | `wsa-feature-review-customer` | `reviews/customer-review-gate-YYYY-MM-DD.md` |
| Interactive Q&A | `sdd-clarify` | spec.md |
| Persistent requirement checklists | `sdd-checklist` | `checklists/*.md` |

Reviewers are read-only and never auto-fix. Each lens runs in its own session so one lens cannot anchor the other.

## Spec review gate
Apply the rules in order. The first rule that matches decides.

| # | Condition | Gate |
| --- | --- | --- |
| 1 | Product `not_ready` or QA `not_testable` | NO-GO |
| 2 | Any CRITICAL finding | NO-GO |
| 3 | Any HIGH finding without an Owner | NO-GO |
| 4 | A `[NEEDS CLARIFICATION]` on a product decision remains | NO-GO |
| 5 | The primary trainee journey is ambiguous | NO-GO |
| 6 | Product `ready` and QA `testable`, no blockers | GO |
| 7 | Both verdicts passing, at least one `_with_gaps` (`ready` + `testable_with_gaps`, `ready_with_gaps` + `testable`, or `ready_with_gaps` + `testable_with_gaps`), every HIGH has an Owner and a remediation | GO WITH GAPS |
| 8 | Anything else, or the merger is unsure | NO-GO |

## Customer review gate
The policy comes from `workflow.json` → `customer_review_policy.discovery` or `.release`: `both`, `success-review`, `support-review`, or `none`.

| # | Condition | Gate |
| --- | --- | --- |
| 0 | Policy `none` | skipped (store `skipped`) |
| 1 | Success `not_ready` or Support `not_supportable` | NO-GO |
| 2 | Any CRITICAL finding | NO-GO |
| 3 | Any HIGH finding without an Owner | NO-GO |
| 4 | The primary trainee journey is ambiguous | NO-GO |
| 5 | Success `ready` and Support `supportable`, no blockers | GO |
| 6 | Both passing, at least one `_with_gaps`, every HIGH owned | GO WITH GAPS |
| 7 | Anything else | NO-GO |

With one dispatched agent, merge that envelope alone: its passing verdict maps to GO, its `_with_gaps` verdict to GO WITH GAPS.

## Revision binding and staleness
- Each saved report records `spec_path`, `spec_revision` (SHA-256), `review_date`, and `gate_id`.
- A verdict is valid only for its bound revision ([gate-revision-binding.md](gate-revision-binding.md)).
- Any spec edit makes the gate stale, including edits by `sdd-clarify` or `evaluate-and-refine`. `Sync-WorkflowRevisions.ps1` sets `stale`.
- Rerun the gate after a spec change, a clarify session, a constitution amendment, or on `force`/`re-review`.
- `customer_review_ux` also binds to `ux_run_id`. A new UI automation run makes it stale.

## Override
- Only for NO-GO. Allowed approvers: the tech lead or the ticket owner (issue assignee).
- The approver accepts each deferred CRITICAL/HIGH finding in writing, in chat.
- Record it in the gate report under `## Override`: approver, date, finding ids, reason, follow-up issue.
- Store the gate as `GO_WITH_GAPS` with `Set-GateStatus.ps1`, and add a decision with `Add-ContextPackDecision.ps1 -Gate <gate> -Text "override: <ids>"`.
- An agent never overrides.

## Calibration
End every gate report with one line: `time-to-ready: <iterations> | false-GO: <n> | false-NO-GO: <n> | overrides: <n>`.
- A false GO is a spec gap found later by tech-lead review or converge.
- A false NO-GO is a blocker the human dismissed as wrong.
- Review the numbers after the first wave of tickets. A lens with more than one false CRITICAL per feature needs its rubric tightened.
