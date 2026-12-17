# sdd-review-specs

Run the spec review gate: a Product review and a QA review in parallel, merged into GO, GO WITH GAPS, or NO-GO, bound to the spec revision.

Pipeline step: `discovery.spec_review` (gate `spec_review`).

**One pass.** `workflow.json` → `review_passes.spec_review` is 1. After it, the operator decides; this gate does not run again on its own.

## Inputs
- `FEATURE_DIR`, `FEATURE_SPEC` from the context pack or `Get-FeaturePrerequisites.ps1 -PathsOnly -RequireSpec`.
- `$ARGUMENTS`: `save` (write the gate report; default in the pipeline), `force` or `re-review` (ignore the dispatch skip), `apply-fixes` (agents may edit the spec; standalone only, after user approval).
- Earlier `FEATURE_DIR/reviews/spec-review-gate-*.md`, if any.
- Merge rules: `.agent/workflow/review-lifecycle.md`. Report shape: `templates/review-reports.md`.

## Outputs
- `FEATURE_DIR/reviews/product-review-YYYY-MM-DD.md` and `qa-review-YYYY-MM-DD.md` (written by the agents).
- `FEATURE_DIR/reviews/spec-review-gate-YYYY-MM-DD.md`.
- The verdict for `gates.spec_review`. The parent records it with `Complete-Unit.ps1`; standalone, this session records it with `Set-GateStatus.ps1`.

## Steps
1. Resolve paths. Return `blocked: run sdd-specify` if spec.md is missing.
2. Standalone only, unless `force`: run `pwsh -File .agent/workflow/scripts/Test-GateDispatch.ps1 -FeatureDir <fd> -Gate spec_review`. On `skip`, return the stored verdict with `unchanged: true`. In the pipeline the parent has run this check.
3. Compute `spec_revision`: `(Get-FileHash <spec.md> -Algorithm SHA256).Hash.ToLower()`. Find the latest gate report. When its revision differs, mark it stale in the new report.
4. Dispatch two subagents in the same message, by agent type (`subagent_type`):
   - `spec-review-product`
   - `spec-review-qa`

   Pass each: `FEATURE_DIR`, `FEATURE_SPEC`, `spec_revision`, `revision_method: sha256`, `$ARGUMENTS`, `orchestrator-mode`, and the path of the context pack. Ask for the envelope only.
5. Never run both lenses in one session. If the Agent tool is not available, run the two agents one after another in separate sessions.
6. Wait for both envelopes. Merge them with the spec review gate rules in review-lifecycle.md.
7. Write the gate report from the `Spec review gate` template: verdict table, combined gate, stale notice, shared blockers, product-only and QA-only top 5, override section, calibration line.
8. Standalone only, record the gate:
   ```powershell
   pwsh -File .agent/workflow/scripts/Set-GateStatus.ps1 -FeatureDir <fd> -Gate spec_review -Status <GO|GO_WITH_GAPS|NO-GO> -AgentsJson '{"product":"<verdict>","qa":"<verdict>"}'
   ```

## Orchestrator mode
- Chat output: the verdict and the gate report path only.
- The agents are read-only in orchestrator mode. Spec fixes come from a Refiner, never from the reviewers.
- On NO-GO, give the parent what the operator needs to decide: each blocker as one line with the spec change that would settle it.

## Standalone mode
- With `apply-fixes`, ask once before any spec edit. After edits the gate is stale; rerun the review.

## Return envelope
```text
status: GO | GO_WITH_GAPS | NO-GO
phase_completed: discovery.spec_review
critical_gaps: [shared blockers, max 5, each with the spec change that settles it]
artifacts_touched: [reviews/spec-review-gate-YYYY-MM-DD.md, reviews/product-review-…, reviews/qa-review-…]
agents: product=<verdict> qa=<verdict>
spec_revision: <sha256>
```

## Next
- GO or GO WITH GAPS → `discovery.customer_review_spec` (or `spec_signoff`, or `design.plan`, per `gate-transitions.md`).
- NO-GO → stop. The parent shows the blockers and asks the operator ([review-lifecycle.md](../review-lifecycle.md) § One pass, then the operator).

## Never
- Never merge verdicts without both envelopes (unless the profile dispatches only one lens).
- Never write `gates.spec_review` by hand.
- Never start a second pass without the operator's yes.
- Never let a reviewer agent ask the user questions.
