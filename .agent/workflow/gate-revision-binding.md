# Gate revision binding

`scripts/Set-GateStatus.ps1` is the only writer of `workflow-state.json` → `gates.<key>`. It normalizes the status (`GO WITH GAPS` → `GO_WITH_GAPS`) and derives `bound_revision` from `revisions.*`, unless `-BoundRevision` is passed.

`bound_revision` is the bare lowercase SHA-256 hex digest of the artifact. A gate bound to several artifacts stores the digests joined with `:`.

```json
"gates": {
  "spec_review": {
    "status": "GO_WITH_GAPS",
    "at": "2026-12-09T12:00:00Z",
    "bound_revision": "1a79a4d60de6718e8e5b326e338ae533…",
    "agents": { "product": "ready_with_gaps", "qa": "testable" }
  }
}
```

| Gate key | Bound to |
| --- | --- |
| `spec_review`, `customer_review_spec`, `spec_signoff` | `revisions.spec.md` |
| `architect_review`, `architecture_signoff` | `revisions.plan.md` |
| `start_implement` | `revisions.tasks.md` + `revisions.acceptance-tests.md`. The tasks.md hash ignores checkbox state, so ticking `[X]` during implementation never makes the gate stale. |
| `tech_lead_review`, `merge_ready` | The worktree HEAD sha (derived automatically). `Complete-Feature.ps1` refuses to open the PR when commits after it touch anything but evidence and traceability. |
| `customer_review_ux`, `ux_acceptance` | `revisions.spec.md` + `workflow-state.json` → `ux_run_id` (`-UxRunId` also records it). No `ux_run_id` yet → always dispatch. |

## Status vocabulary

| Envelope | Stored |
| --- | --- |
| GO / GO WITH GAPS / NO-GO | `GO` / `GO_WITH_GAPS` / `NO-GO` |
| approved / approved_with_gaps / rejected | same |
| merge_ready / merge_ready_with_gaps / not_merge_ready | same |

Human gates use `approve`, `reject`, `defer`, `skip`, `skipped`.

## Staleness check
Before proceeding past a gate, compare `bound_revision` with the current revision. When they differ, set the gate `stale` and re-run it. `scripts/Sync-WorkflowRevisions.ps1` does this automatically for the artifact-bound gates; how the orchestrator re-runs a stale gate is in [wsa-feature-run.md](wsa-feature-run.md) § Stale gates.

## Dispatch skip
Before a gate-bound agent step (`spec_review`, `customer_review_spec`, `architect_review`, `tech_lead_review`, `customer_review_ux`), run `scripts/Test-GateDispatch.ps1 -Gate <key>`. On `{"action":"skip"}` do not dispatch. Append history with `-GateStatus unchanged`. The check never skips a `stale` gate.
