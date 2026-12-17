# Gate transitions

What follows each verdict. The parent records verdicts with `Complete-Unit.ps1`, which writes `workflow-state.json` → `gates.<key>` and prints the next phase. How often a review may run is in [review-lifecycle.md](review-lifecycle.md) § One pass, then the operator.

Persist `GO_WITH_GAPS` with underscores.

## Agent gates

| Gate key | Verdict | Next action |
| --- | --- | --- |
| `spec_review`, `customer_review_spec` | GO / GO WITH GAPS | Next step. Owned HIGH gaps go into the gate brief. |
| `spec_review`, `customer_review_spec` | NO-GO | Stop and ask the operator |
| `architect_review` | approved / approved_with_gaps | `design.refine_plan`. The Refiner gets the report and settles every HIGH finding. |
| `architect_review` | rejected | High risk with a pass left: the Refiner fixes the plan, then one more review. Otherwise stop and ask. |
| `tech_lead_review` | merge_ready, no HIGH finding | Complete `release.refine_code` without a dispatch |
| `tech_lead_review` | merge_ready_with_gaps / not_merge_ready | `release.refine_code`, then `tech_lead_review` again for the delta |
| `tech_lead_review` (delta) | passing | Go on; gaps go into the brief |
| `tech_lead_review` (delta) | not_merge_ready | Stop and ask. A pass left (high risk) is used only on the operator's yes. |
| `customer_review_ux` | GO / GO WITH GAPS | Release brief |
| `customer_review_ux` | NO-GO | Stop and ask. After a fix: final verify, `tech_lead_review` delta, `release.ui_automation`, `customer_review_ux`. |

## Human gates

| Gate key | `approve` | `reject` / `defer` |
| --- | --- | --- |
| `workflow_approve` | Create the run | Stop |
| `spec_signoff` | Go on. In a batch: with the others. | Stop → spec fix |
| `test_infra_proposal` | A worker writes `test-infra-proposal.md`; then `design.architect_review` | Stop, or unit-only verification. `skip`: [human-gate-tiers.md](human-gate-tiers.md). |
| `architecture_signoff` | Go on | Stop → plan fix |
| `start_implement` | `implement.phase` | Stop |
| `merge_ready`, `ux_acceptance` | `release.open_pr`, with the separate yes to the push | Stop |

When the operator rejects after a batch, the fix starts at the rejected artifact: spec → `sdd-clarify` with the operator's text as `answers`, then plan and tasks are checked by `execution.analyze`.

## E&R exits

| Exit | Action |
| --- | --- |
| `approved` | Next phase |
| `refined`, nothing critical unresolved | Next phase; unresolved items go into the next brief |
| `refined` with an unresolved critical item | Stop |
| `blocked` or `blocked: no-progress` | Stop |

## Staleness

| Revision change | Gates set to `stale` |
| --- | --- |
| `spec.md` | `spec_review`, `customer_review_spec`, `spec_signoff` |
| `plan.md` | `architect_review`, `architecture_signoff` |
| `tasks.md` or `acceptance-tests.md` | `start_implement`, unless its status is `pending`, `skipped`, or absent |

A stale agent gate whose pass is used up is carried into the next gate brief. A stale human gate is asked again with the next gate.

## Completion
`Complete-Feature.ps1 -Push` opens the PR and sets the label `agent:review`. Never merge.
