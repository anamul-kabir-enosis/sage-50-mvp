# Parallel features

Several `/wsa-feature` runs can work at the same time, each in its own Claude Code session. Isolation comes from the five mechanisms below, which replace the old repository's sparse checkouts and integration port slots.

| Concern | Mechanism |
| --- | --- |
| Source tree | One git worktree per ticket: `Sources/.worktrees/wsa-nn-<slug>/` on branch `wsa-nn-<slug>`, made by `New-FeatureWorktree.ps1` |
| Artifacts | One `FEATURE_DIR` per ticket: `Sources/specs/wsa-nn-<slug>/` in the **main** checkout (gitignored), shared by the run's workers |
| File conflicts | `owned_paths` from the issue are copied into `workflow.json`. `Test-OwnedPaths.ps1` blocks commits that touch any other file. Shared files (`res/ids_*.h`, `Cmd*.cpp` stubs, props) were pre-allocated by WSA-02 with per-ticket sections. |
| Databases | Each ticket has its own `WSA_CATALOG_DB=wsa_catalog_wsann` and test-database prefix `WSA_TEST_DB_PREFIX=wsa_test_wsann_`. Both come from `FEATURE_DIR/feature-env.ps1`. Test fixtures (WSA-05) must create databases only with that prefix and drop them in teardown. |
| Desktop UI | FlaUI and the app need the interactive desktop. `Invoke-UiLock.ps1` serializes UI runs per machine: the others wait for up to 45 minutes, then return `blocked: ui-lock`. |

## Rules
- Build output stays inside each worktree (`bin/`, `obj/`, `Debug/`, `Release/` under the worktree), so parallel MSBuild runs do not collide. Never point `OutDir` at a shared folder.
- COM registration is machine-wide. The session-status COM server (WSA-04) must be registered per user from the worktree being tested, and the registration helper must report which worktree's binary is registered. Run UI or COM tests only under the UI lock, which then also serializes registration.
- psqlODBC DSNs are not used. Connection strings are built from the env vars, so no DSN is shared.
- Two runs whose `owned_paths` overlap must not run in parallel. Pre-intake checks the overlap. When it is real, run the tickets one after the other, or split the file through a contract-change issue.
- Merge order follows the issue dependency graph. After a dependency merges, rebase the dependent branch: `git -C <worktree> fetch origin; git -C <worktree> rebase origin/<base>`. Then run `Sync-WorkflowRevisions.ps1` and re-run verify. A rebase after `release.tech_lead_review` rewrites the approved commits: re-run `tech_lead_review` and `merge_ready` afterwards (`Complete-Feature.ps1` refuses otherwise).

## Cleanup
Merged worktrees cost about 350 MB each and slow every search in the repository. List them, then remove them after the operator's yes:
```powershell
pwsh -File .agent/workflow/scripts/Remove-MergedWorktrees.ps1
pwsh -File .agent/workflow/scripts/Remove-MergedWorktrees.ps1 -Remove -DeleteBranch
```
The first line only reports. A worktree is removed only when its PR is merged at the branch's current commit and its tree is clean. Pre-intake runs the report for every new ticket.

For one branch, also one that was abandoned, use the `remove-worktrees` skill or `Remove-FeatureWorktree.ps1 -Branch wsa-nn-<slug> [-DeleteBranch] [-DropDatabases]`. It archives `FEATURE_DIR` to `specs/.archive/`.
