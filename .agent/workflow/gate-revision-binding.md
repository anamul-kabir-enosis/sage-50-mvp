# Gate revision binding

`scripts/Complete-Unit.ps1` (the parent) and `scripts/Set-GateStatus.ps1` (standalone phases) are the only writers of `workflow-state.json` → `gates.<key>`. They share one function, which normalizes the status (`GO WITH GAPS` → `GO_WITH_GAPS`) derives `bound_revision` from `revisions.*`, unless `-BoundRevision` is passed, and counts a new verdict as one pass (`passes`).

`bound_revision` is the bare lowercase SHA-256 hex digest of the artifact. A gate bound to several artifacts stores the digests joined with `:`.

```json
"gates": {
  "spec_review": {
    "status": "GO_WITH_GAPS",
    "at": "2026-12-09T12:00:00Z",
    "bound_revision": "1a79a4d60de6718e8e5b326e338ae533…",
    "passes": 1,
    "agents": { "product": "ready_with_gaps", "qa": "testable" }
  }
}
```

| Gate key | Bound to |
| --- | --- |
| `spec_review`, `customer_review_spec`, `spec_signoff` | `revisions.spec.md` |
| `architect_review`, `architecture_signoff` | `revisions.plan.md` |
| `start_implement` | `revisions.tasks.md` + `revisions.acceptance-tests.md`. The tasks.md hash ignores checkbox state, so ticking `[X]` during implementation never makes the gate stale. |
| `tech_lead_review`, `merge_ready` | The worktree HEAD sha (derived automatically). `Complete-Feature.ps1` and the `pre-push` hook refuse when commits after it touch anything but evidence and traceability. `test_session.final_verify.commit` is bound the same way. |
| `customer_review_ux`, `ux_acceptance` | `revisions.spec.md` + `workflow-state.json` → `ux_run_id` (`-UxRunId` also records it). No `ux_run_id` yet → always dispatch. |

## Status vocabulary

| Envelope | Stored |
| --- | --- |
| GO / GO WITH GAPS / NO-GO | `GO` / `GO_WITH_GAPS` / `NO-GO` |
| approved / approved_with_gaps / rejected | same |
| merge_ready / merge_ready_with_gaps / not_merge_ready | same |

Human gates use `approve`, `reject`, `defer`, `skip`, `skipped`.

## Staleness check
`Sync-WorkflowRevisions.ps1` compares `bound_revision` with the current revision of each artifact-bound gate and sets `stale` when they differ. `Complete-Unit.ps1` runs it after every unit.

## Dispatch decision
Before a gate-bound agent step, run `scripts/Test-GateDispatch.ps1 -Gate <key>`:

| Action | Meaning |
| --- | --- |
| `skip` | Passed, and the bound revision still matches |
| `dispatch` | Not reviewed yet, or a pass is left under `workflow.json` → `review_passes` |
| `carry` | Passed earlier, the artifact changed, no pass left: name it in the next gate brief |
| `ask` | Not passed, no pass left: the operator decides |

What the parent does with each is in [wsa-feature-run.md](wsa-feature-run.md) § Reviews.
