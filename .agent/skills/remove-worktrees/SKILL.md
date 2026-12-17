---
name: remove-worktrees
description: Remove finished wsa feature worktrees under Sources/.worktrees/, optionally drop their PostgreSQL databases and archive their FEATURE_DIR, with confirmation first. Use when asked to remove, clean up or prune worktrees or finished features.
---

# Remove Worktrees

Clean up feature worktrees after their PRs are merged or abandoned.

## When to use
- "Remove the worktrees", "clean up finished features", "prune WSA-09".

## All merged worktrees at once
1. Run `pwsh -File .agent/workflow/scripts/Remove-MergedWorktrees.ps1`. It only reports: folder, PR, size, and why a worktree is kept.
2. Show the removable ones with the total size. Say that removal deletes the folders for good, keeps the branches unless the user also wants them deleted, and archives each `FEATURE_DIR` to `specs/.archive/`. Ask.
3. On a yes: the same command with `-Remove` (and `-DeleteBranch` when asked). Report the result.

Use the steps below for one named worktree, an abandoned branch, or to drop databases.

## Inputs
- Branch names or ticket keys. When missing, list the candidates and ask.
- Whether to delete the local branch and drop the feature databases (default: keep both).

## Steps
1. List the worktrees: `git worktree list --porcelain`. Keep only paths under `<repo>/.worktrees/wsa-*`.
2. For each candidate, show: the branch, `git -C <wt> status --short`, unpushed commits (`git -C <wt> log @{u}..` or "no upstream"), and the PR state (`gh pr list --head <branch> --state all --json number,state`).
3. Report every worktree outside `.worktrees/` as skipped. Do not touch it.
4. Show the plan to the user: worktrees to remove, branches to delete, and databases to drop (`wsa_catalog_<key>`, `wsa_test_<key>_*`). Ask for confirmation.
5. For a dirty worktree, show the changes. Ask whether to commit, move, or discard them. Never discard without an explicit answer.
6. Run the removal per branch: `pwsh -File .agent/workflow/scripts/Remove-FeatureWorktree.ps1 -Branch <branch> [-DeleteBranch] [-DropDatabases] -Confirm:$false`. Pass `-Confirm:$false` only after the user's confirmation in step 4.
7. Report the JSON result for each branch.

## Output format
```text
Removed: <branch> — worktree removed, branch kept|deleted, DBs dropped: <list|none>, FEATURE_DIR archived|kept
Skipped: <path> — <reason>
```

## Done when
- Every confirmed worktree is removed, and every skipped one has a reason.

## Never
- Never delete a branch with unpushed commits or an open PR.
- Never drop a database whose name does not start with `wsa_`.
- Never remove a worktree that another live session is using (check `Invoke-UiLock.ps1 -Status` and ask).
