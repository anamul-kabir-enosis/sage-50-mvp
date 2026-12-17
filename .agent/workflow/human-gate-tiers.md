# Human gate tiers

Pipeline steps of `kind: human_gate` are **hard stops** for `wsa-feature-run`. The parent does not continue to the next agent step until the operator's decision is recorded in `workflow-state.json` → `gates.<key>`. An agent gate GO, an E&R `approved`, or orchestrator confidence never satisfies a human gate.

Modes come from `workflow.json` → `human_gates`. Intake copies them from `profiles/_shared/risk-tiers.json` for the feature's risk tier, together with `gate_batches`.

## Batches
Gates of one batch are asked in one message, at the place of the last one. The steps between them run before the question.

| Tier | Stops of a run without a UI surface |
| --- | --- |
| low | approval screen · `merge_ready` + push |
| medium | approval screen · questions · `spec_signoff` + `architecture_signoff` + `start_implement` · `merge_ready` + push |
| high | approval screen · questions · `spec_signoff` · `architecture_signoff` + `start_implement` · `merge_ready` + push |

- With a UI surface, `ux_acceptance` joins `merge_ready`.
- `test_infra_proposal` is never batched: the plan depends on its answer.
- A batch trades stops for possible rework: a spec rejected at the medium batch also costs the plan and tasks. High risk therefore keeps `spec_signoff` apart. Change `gate_batches` in risk-tiers.json, not the docs, to move a stop.
- An approval of the batch is one recorded decision per gate.

## Modes

| Mode | Orchestrator behaviour |
| --- | --- |
| `mandatory` | Always pause. Record the decision. Proceed only on `approve`. |
| `optional` | Present the brief. Auto-skip when the operator sends `auto` or replies `skip`. Otherwise pause and wait for an explicit decision. |
| `off` | Skip. Set `gates.<key>.status: skipped`. Proceed. |
| `mandatory_when_partial` | Run only when `test-profile.md` status is `partial` or `missing`. Otherwise `skipped`. |

## Status vocabulary

| Status | Meaning |
| --- | --- |
| `pending` | Not reached yet |
| `approve` | Operator approved |
| `reject` | Operator rejected — stop the pipeline |
| `defer` | Operator deferred — stop until resumed |
| `skip` | Operator skipped an optional gate |
| `skipped` | Tier `off`, or `mandatory_when_partial` did not apply |

Agent gates use their own statuses (`GO`, `approved`, `merge_ready`, …) — see [gate-transitions.md](gate-transitions.md).

## Optional gate resolution
1. Present a one-screen brief: ticket, phase outcome, recommendation, artifact paths. Paste no artifact content.
2. Stop. Wait for `approve`, `reject` or `defer`; `skip` too, but only for an `optional` gate (a `mandatory` gate never accepts `skip`). Do not proceed on silence.
3. In an unattended run, treat a missing answer as `defer` and stop.

## Release branching
After `release.refine_code`:

| Condition | Next phase |
| --- | --- |
| `workflow.json` → `ui_surface: true` (MFC dialog or WinForms form changed) | `release.ui_automation` → `release.customer_review_ux` → `merge_ready` + `ux_acceptance` together |
| `human_gates.ux_acceptance` is `mandatory` and the spec has a P1 UI acceptance criterion | Same as above |
| Otherwise (data, posting, schema, build, or bridge-only change) | Skip `release.ui_automation` and `release.customer_review_ux`. `merge_ready` is asked alone. |

## `test_infra_proposal` skip
When the operator chooses `skip`:
1. Set `test-profile.md` status to `ready` with the note `operator_override: skip_infra_setup`.
2. Set `gates.test_infra_proposal.status: skip`.
3. Set `workflow.json` → `primary_verification` to the unit tag of the profile (`unit-managed` or `unit-native`).
4. Do not write `test-infra-proposal.md`.
5. Continue with `design.architect_review`.
