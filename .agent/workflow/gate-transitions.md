# Gate transitions

The orchestrator applies this table after each agent envelope or human decision. It writes `workflow-state.json` → `gates.<key>` only through `scripts/Set-GateStatus.ps1` ([gate-revision-binding.md](gate-revision-binding.md)).

Persist `GO_WITH_GAPS` with underscores.

## Agent gates

| Gate key | Verdict | Next action |
| --- | --- | --- |
| `spec_review` | GO / GO WITH GAPS | `discovery.customer_review_spec` |
| `spec_review` | NO-GO | Stop → `discovery.clarify` → re-run `spec_review` |
| `customer_review_spec` | GO / GO WITH GAPS | `discovery.spec_signoff` (or `design.plan` when the gate is `off`) |
| `customer_review_spec` | NO-GO | Stop → clarify → re-run `customer_review_spec` |
| `architect_review` | approved | `design.refine_plan` |
| `architect_review` | approved_with_gaps | `design.refine_plan` (E&R must own every HIGH finding) |
| `architect_review` | rejected | Stop → fix the plan → re-run `architect_review` |
| `tech_lead_review` | merge_ready | `release.refine_code` (skip when there are no findings) → `release.merge_ready` |
| `tech_lead_review` | merge_ready_with_gaps | `release.refine_code` → re-run `tech_lead_review` once (when refine committed). A second `merge_ready_with_gaps` goes to `merge_ready` with the gaps in the brief; no further loop. |
| `tech_lead_review` | not_merge_ready | Stop → fix → re-run `tech_lead_review` |
| `customer_review_ux` | GO / GO WITH GAPS | `release.ux_acceptance` |
| `customer_review_ux` | NO-GO | Stop → fix → re-run `release.ui_automation` and `customer_review_ux` |

## Human gates

| Gate key | Decision | Next action |
| --- | --- | --- |
| `workflow_approve` | approve | `discovery.specify` |
| `workflow_approve` | reject | Stop |
| `spec_signoff` | approve | `design.plan` |
| `spec_signoff` | defer / reject | Stop |
| `test_infra_proposal` | accept (`approve`) | Write `test-infra-proposal.md`; continue `design.architect_review` |
| `test_infra_proposal` | reject | Stop, or set unit-only verification in `workflow.json` |
| `test_infra_proposal` | skip | See [human-gate-tiers.md](human-gate-tiers.md) |
| `architecture_signoff` | approve | `execution.acceptance_test_design` |
| `architecture_signoff` | reject | Stop → fix the plan |
| `start_implement` | approve | `implement.phase` |
| `merge_ready` | approve | Release branching in [human-gate-tiers.md](human-gate-tiers.md) |
| `ux_acceptance` | approve | `status: completed` |
| `ux_acceptance` | reject | Stop |

## E&R exits

| Status | Action |
| --- | --- |
| `approved` | Next phase |
| `minor_only_exit` or `approved_with_minor` | Next phase; log the gaps |
| `max_iterations` with critical findings | Stop |
| `blocked` or `blocked: no-progress` | Stop |

Always pass `max_iterations: 3`.

## Staleness

| Revision change | Gates set to `stale` |
| --- | --- |
| `spec.md` | `spec_review`, `customer_review_spec`, `spec_signoff` |
| `plan.md` | `architect_review`, `architecture_signoff` |
| `tasks.md` or `acceptance-tests.md` | `start_implement`, unless its status is `pending`, `skipped`, or absent |

Re-run stale gates before proceeding.

## Completion
When the pipeline completes, set the GitHub issue label `agent:review` and open the PR ([pr-description-format.md](../rules/pr-description-format.md)). Never merge.
