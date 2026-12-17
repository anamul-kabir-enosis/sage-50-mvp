# Pre-intake

Cheap checks before anything is created, then **one** approval screen. The operator answers once.

1. **Dry run.** Accept `#n`, `WSA-nn`, an issue URL or a `wsa-nn-*` branch:
   ```powershell
   pwsh -File .agent/workflow/scripts/Invoke-Intake.ps1 -Issue <n|WSA-nn> -TddMode wave -WhatIf [-RiskTier <tier>] [-Grill]
   ```
   It creates nothing and prints key, title, branch, profile, layers, risk tier, `owned_paths`, `open_dependencies`, `enabled_steps`, `disabled_steps`, `human_stops`, the E&R cap, `review_passes` and `code_graph`. When it fails (no `[WSA-nn]` title, no `**Owns:**` paths, `gh` not authenticated), stop and name what to fix.
2. **Other runs.** A `specs/wsa-nn-*` folder or `.worktrees/wsa-nn-*` worktree exists → offer `resume` instead. Check that no other active feature owns an overlapping path ([parallel-features.md](parallel-features.md)).
3. **Merged worktrees.** Run `Remove-MergedWorktrees.ps1`. It only reports. When it lists any, offer the cleanup in one line on the screen; run it with `-Remove` only on a yes to that line.
4. **Grilling trial.** When the operator did not pass `grill`, no finished run has a `decisions.md` yet, and the ticket is medium or high risk, propose it in one line. It replaces clarify, so the number of stops stays the same.
5. **Approval screen**, one message:
   - ticket, branch, profile, layers, risk tier, `ui_surface`;
   - owned paths;
   - **open dependencies** (work that needs an unmerged one blocks at verify);
   - steps that are off, the points where the run will stop for the operator (`human_stops`), the E&R cap and the review passes;
   - the `code_graph` line as printed (information, not a question: intake refreshes the worktree copy by itself);
   - TDD mode, when `tdd:` was not passed: `wave` (recommended: all tests of a story, then its code) or `canonical` (one test and its code at a time);
   - "Approve starts the run: branch, worktree, commits on that branch, and the `agent:*` labels on the issue. Nothing is pushed before a separate yes."
6. Wait for `approve` / `reject` / `defer`, with any toggles, tier or mode. A changed tier or `grill` → repeat the dry run and show only what changed. The base branch is `config.json` → `base_branch` unless the operator names another (`-BaseBranch`).

Then go on with [wsa-feature-run.md](wsa-feature-run.md) § Intake, step 2.
