# WSA Feature — UI Automation

Run the ticket's FlaUI tests against the built desktop app in Debug and Release, under the machine-wide desktop UI lock. Capture screenshots and logs as the evidence for the UX gates.

Phase id: `release.ui_automation`. This step replaces the browser/Playwright step of the original workflow. It is enabled only when `workflow.json` → `ui_surface: true`.

## Inputs

| Input | Source |
| --- | --- |
| `FEATURE_DIR`, `WORKTREE`, `ticket_key` | `context-pack.md` |
| `ui_surface` | `workflow.json`. When it is false, return `skipped`. |
| UI scope | `acceptance-tests.md` rows with tier `ui-automation` or `acceptance-full`, and their area filter in `test-profile.md` |
| Gates | `workflow-state.json` → `gates.tech_lead_review` must be `merge_ready` or `merge_ready_with_gaps` |
| Commands | [verify-matrix.md](../verify-matrix.md) rows `ui-automation` and `acceptance-full` |

## Outputs

- `docs/evidence/<ticket_key>/ui/<ux_run_id>/` in the worktree, containing:
  - `Debug/` and `Release/`: TRX files, a screenshot per UI test (final state, plus the failure state on failure), and the app logs.
  - `summary.md`: scenario id → test → result → screenshot file, per configuration.
- `workflow-state.json` → `ux_run_id`.
- `docs/traceability/<ticket_key>.md`: UI evidence links on the scenario rows.

## Steps

1. If `ui_surface` is false, return `skipped`. The parent disables `release.customer_review_ux` and `release.ux_acceptance`.
2. Check that `tech_lead_review` passed. Otherwise return `blocked: tech_lead_review not passed`.
3. Create `ux_run_id` = `ui-YYYYMMDD-HHMMSS` (UTC). Create the evidence folder.
4. Dot-source `FEATURE_DIR/feature-env.ps1`. Reset the fixtures with `tools/reset-fixtures.ps1` against the feature catalog (`$env:WSA_CATALOG_DB`).
5. For each configuration (`Debug`, then `Release`), build and run under the lock:

   ```powershell
   pwsh -File .agent/workflow/scripts/Invoke-UiLock.ps1 -Owner <ticket_key> -Command 'pwsh -File build/build.ps1 -Configuration <Config> -Test -Integration -Filter "TestCategory=UI&FullyQualifiedName~<Area>"'
   ```
   `-Command` is one string; keep the inner filter in double quotes.

   - The filter covers the ticket's UI tests only. Use the area from test-profile.md.
   - Run WSA-19's `tools/run-acceptance.ps1` instead only when a task carries the `acceptance-full` tag.
6. Collect the TRX file, the screenshots written by the WSA-07 harness (`TestResults/`) and the app logs into `<ux_run_id>/<Config>/`.
7. Write `summary.md`. Every scenario in scope must have a result and a screenshot path.
8. Write `ux_run_id` into `workflow-state.json`. Change no other key. Then run `Sync-WorkflowRevisions.ps1`.
9. Commit the evidence, pass or fail, so the tree stays clean for `release.open_pr`:
   - run `pwsh -File .agent/workflow/scripts/Test-OwnedPaths.ps1 -FeatureDir <FEATURE_DIR>`;
   - `git -C <WORKTREE> add -- docs/evidence/<ticket_key>/ui/<ux_run_id> docs/traceability/<ticket_key>.md`;
   - `git -C <WORKTREE> commit -m "<ticket_key> - Add UI evidence <ux_run_id>"`.
   Stage nothing else. Then check `git -C <WORKTREE> status --porcelain` is empty.
10. On failure, return `fail` with the failing tests. Do not fix code here.

## Lock handling

- Another workflow holding the lock is expected. Wait for it; `Invoke-UiLock.ps1` polls every 15 s up to `ui_lock.timeout_minutes`.
- On timeout, return `blocked` and name the holder from `Invoke-UiLock.ps1 -Status`.
- Never kill another workflow's app process.

## Orchestrator mode

Chat gets the envelope only. The parent then dispatches `release.customer_review_ux` with `ux_run_id`.
- A wait for the UI lock can outlast one shell call: run the command in the background and wait for it to finish.

## Standalone mode

Same steps. Ask before running Release when the user asked for one configuration only.

## Return envelope

```text
status: pass | fail | blocked | skipped
phase_completed: release.ui_automation
critical_gaps: [failing tests | lock holder | missing harness]
artifacts_touched: [docs/evidence/<key>/ui/<ux_run_id>/**, docs/traceability/<key>.md, FEATURE_DIR/workflow-state.json]
ux_run_id: ui-YYYYMMDD-HHMMSS
evidence_path: <abs path>
commit: <sha>
results: { Debug: pass|fail, Release: pass|fail }
failed_tests: [Class.Method ...]
```

## Next

- `pass` → `release.customer_review_ux`.
- `fail` → the parent stops and routes to `implement.phase` with the failing tests, then re-runs `release.tech_lead_review`.

## Never

- Never run UI tests outside `Invoke-UiLock.ps1`.
- Never run against the shared catalog database.
- Never commit screenshots outside `docs/evidence/<ticket_key>/`.
