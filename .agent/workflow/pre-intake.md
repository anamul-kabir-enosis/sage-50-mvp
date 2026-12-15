# Pre-intake

The parent does these chat steps before `Invoke-Intake.ps1`. They are cheap, deterministic checks. They replace the old repository, sparse-checkout and graphify-merge questions, because this project is a single repository with one graph (`src/`), which `intake.prepare_workspace` copies into the worktree after the run is approved.

1. **Resolve the ticket.**
   - Accept `#n`, `WSA-nn`, an issue URL, or a `wsa-nn-*` branch.
   - Dry-run it:
     ```powershell
     pwsh -File .agent/workflow/scripts/Invoke-Intake.ps1 -Issue <n|WSA-nn> -TddMode wave -WhatIf
     ```
   - This prints the key, title, branch, profile, layers, risk tier, `owned_paths` and `open_dependencies`. It creates nothing.
   - If it fails (no `[WSA-nn]` title, or no `**Owns:**` paths), stop and tell the operator what to fix on the issue.
2. **Check that no other run owns the ticket.**
   - Look for an existing `specs/wsa-nn-*` folder or `.worktrees/wsa-nn-*` worktree.
   - If one exists, offer `resume` instead of a new intake.
   - Also check whether another active feature's `owned_paths` overlap this one ([parallel-features.md](parallel-features.md)).
3. **Dependencies.**
   - Show `open_dependencies`.
   - The operator either proceeds (the spec and plan phases can run; implement may block) or defers the ticket.
4. **Risk tier.**
   - Show the profile default.
   - The operator can override it with `risk:low|medium|high`. Native posting, bridge, database and cross-stack profiles default to high or medium.
5. **TDD mode.** Ask on every run:
   - `wave`: all tests for a story, then its implementation.
   - `canonical`: one test → implementation pair at a time.
6. **Base branch.**
   - Default: `config.json` → `base_branch`.
   - The operator may name another base, for example a dependency's merged branch. Pass `-BaseBranch`.

Then run `Invoke-Intake.ps1` without `-WhatIf` ([wsa-feature-run.md](wsa-feature-run.md) § Intake).
