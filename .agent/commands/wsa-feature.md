---
description: Run the end-to-end wsa-feature agentic workflow for one GitHub issue (WSA-nn) — intake, spec, plan, tasks, TDD implementation, reviews, PR.
argument-hint: <#issue|WSA-nn> [risk:low|medium|high] [tdd:wave|canonical] [resume]
---

# WSA Feature Workflow

Read and execute [workflow/wsa-feature-run.md](../workflow/wsa-feature-run.md). That file holds the orchestrator logic. `.agent/skills/wsa-feature-run/SKILL.md` is only a manual wrapper.

Arguments: `$ARGUMENTS`

## Pre-intake (before any intake script)
Follow [pre-intake.md](../workflow/pre-intake.md). In short:
1. **Ticket.** Resolve the issue: `gh issue view <n> --json number,title,body,state,labels`. Confirm the `[WSA-nn]` key, the owned paths and the dependencies with the operator.
2. **Dependencies.** List the open "Depends on" issues. When one is open, ask whether to continue against stubs or stop.
3. **TDD mode.** Ask `wave` or `canonical` on every run, unless `tdd:` was passed.
4. **Risk tier.** Propose the profile default from `Resolve-Profile.ps1 -Issue <n>`. Use `risk:` when passed.
5. **Then** run `pwsh -File .agent/workflow/scripts/Invoke-Intake.ps1 -Issue <n> -TddMode <mode> [-RiskTier <tier>]` from the main checkout.

With `resume`, skip intake. Resolve FEATURE_DIR with `Get-FeaturePrerequisites.ps1 -PathsOnly`, read `workflow-state.json` → `current_phase`, and continue from there.

## Non-negotiable
- **Locations.** FEATURE_DIR is `<repo>/specs/wsa-<nn>-<slug>/`. Code changes happen only in `<repo>/.worktrees/wsa-<nn>-<slug>/`. Never commit `specs/`, `.worktrees/`, `.claude/` or `.scratchpad/`.
- **Subagents.** The parent runs scripts, human gates and Task dispatch only. Each enabled agent step or short circuit is a Task worker that reads its phase doc. The parent never runs a phase doc inline.
- **Human gates are hard stops.** Every enabled `human_gate` step waits for the operator to answer approve, reject, defer or skip. Record the answer with `Set-GateStatus.ps1` and `Add-ContextPackDecision.ps1`.
- **Continuous execution.** After `workflow_approve`, run units back to back. Stop only at an enabled human gate, a `blocked` envelope, or a NO-GO.
- **Separate approvals.** `workflow_approve` approves the pipeline configuration only, not spec.md, plan.md or tasks.md.
- **Outward actions.** Pushing, opening the PR, and commenting on or labelling issues need the operator's explicit yes in chat at `release.open_pr`.
- **Token efficiency.** Follow [token-efficiency.md](../workflow/token-efficiency.md). Chat gets phase status and paths only.
