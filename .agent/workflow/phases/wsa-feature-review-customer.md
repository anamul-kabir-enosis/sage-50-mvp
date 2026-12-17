# WSA Feature — Customer Review (Success + Support)

Dispatch the Success and/or Support reviewer agents according to policy, merge their envelopes into one GO / GO WITH GAPS / NO-GO verdict, and record the gate.

Phase ids: `discovery.customer_review_spec` (gate `customer_review_spec`) and `release.customer_review_ux` (gate `customer_review_ux`).

## Inputs

| Input | Source |
| --- | --- |
| `gate_context` | `customer_review_spec` or `customer_review_ux` (parent prompt) |
| `FEATURE_DIR`, `FEATURE_SPEC` | `context-pack.md` or `Get-FeaturePrerequisites.ps1 -PathsOnly -RequireSpec` |
| Policy | `workflow.json` → `customer_review_policy.discovery` (spec gate) or `.release` (ux gate): `both`, `success-review`, `support-review`, `none` |
| `spec_revision` | `workflow-state.json` → `revisions["spec.md"]` (run `Sync-WorkflowRevisions.ps1` first) |
| `ux_run_id`, UI evidence | `workflow-state.json` → `ux_run_id`; `docs/evidence/<ticket_key>/ui/<ux_run_id>/` (ux gate only) |
| `$ARGUMENTS` | `save`, `force`, `apply-fixes` |
| Merge rules | [review-lifecycle.md](../review-lifecycle.md) § Customer review gate |

## Outputs

- `FEATURE_DIR/reviews/success-review-YYYY-MM-DD.md` and/or `support-review-YYYY-MM-DD.md`, written by the agents when `save` is given.
- `FEATURE_DIR/reviews/customer-review-gate-YYYY-MM-DD.md` with `save`.
- The verdict for `gates.<gate_context>`. The parent records it with `Complete-Unit.ps1`; standalone, this session records it with `Set-GateStatus.ps1`.

## Steps

1. Run `Sync-WorkflowRevisions.ps1`. Read `spec_revision`. For the ux gate, read `ux_run_id`.
   - If `ux_run_id` is null, return `blocked: run release.ui_automation first`.
2. Standalone only: run `Test-GateDispatch.ps1 -Gate <gate_context>`. On `skip`, return the stored status. `force` overrides the skip. In the pipeline the parent has run this check.
3. With policy `none`: return `skipped`.
4. Dispatch the agents in parallel, by agent type (`subagent_type`). Never run both lenses in one session.

   | Policy | Agents |
   | --- | --- |
   | `both` | `success-review` and `support-review` |
   | `success-review` | Success only |
   | `support-review` | Support only |

   Pass each agent:
   - `FEATURE_DIR`, `FEATURE_SPEC`, `spec_revision` and `gate_context`.
   - The ux gate also gets `ux_run_id` and the evidence folder.
   - `$ARGUMENTS` and `orchestrator-mode`.

   Agents are read-only unless `apply-fixes` is given.
5. Collect the envelopes only. Merge with the customer review gate rules in `review-lifecycle.md`. When only one agent ran, merge that envelope only.
6. With `save`, write the gate report: header, verdict table, combined gate, shared blockers, Success-only (top 5), Support-only (top 5), Override.
7. Standalone only, record the gate:

   ```powershell
   pwsh -File .agent/workflow/scripts/Set-GateStatus.ps1 -FeatureDir <FEATURE_DIR> -Gate <gate_context> -Status <GO|GO WITH GAPS|NO-GO> `
     -AgentsJson '{"success":"<verdict>","support":"<verdict>"}' [-UxRunId <ux_run_id>]
   ```

   The script stores `GO WITH GAPS` as `GO_WITH_GAPS`. For the ux gate it binds the revision to `spec sha:ux_run_id`.
8. On `GO WITH GAPS`, list the owned HIGH items in `critical_gaps`. The parent records them as the gate's decision line.

## Review focus for this product

- **Success**: does the trainee learn the Sage-50-style workflow (company → lists → inventory → sales invoice → posting)? Are menus, terms and messages consistent with the trainee guide?
- **Support**: failed post, session switch with a dirty window, database unavailable, migration failure. Messages must name the record and the next action. Logs must be collectable.
- **UX gate**: judge the FlaUI screenshots and logs for empty, error and busy states. Do not launch the app yourself.

## Orchestrator mode

Chat gets the verdict and the report path only. The parent applies [gate-transitions.md](../gate-transitions.md).

## Standalone mode

Resolve paths with `Get-FeaturePrerequisites.ps1`. Ask for `gate_context` when it is missing. Print the combined verdict and the top blockers.

## Return envelope

```text
status: GO | GO_WITH_GAPS | NO-GO | skipped | blocked
phase_completed: discovery.customer_review_spec | release.customer_review_ux
critical_gaps: [top blockers with ids and owners]
artifacts_touched: [FEATURE_DIR/reviews/*.md]
agents: { success: <verdict|n/a>, support: <verdict|n/a> }
bound_revision: <hash[:ux_run_id]>
```

## Next

Per gate-transitions.md:
- `customer_review_spec`: GO / GO_WITH_GAPS → `discovery.spec_signoff`, or `design.plan` when sign-off is off. NO-GO → stop; the operator decides ([review-lifecycle.md](../review-lifecycle.md) § One pass, then the operator).
- `customer_review_ux`: GO / GO_WITH_GAPS → `release.ux_acceptance`. NO-GO → stop, fix, re-run `release.ui_automation`.

## Never

- Never write `workflow-state.json` gates by hand.
- Never return GO when an agent returned `not_ready` or `not_supportable`.
