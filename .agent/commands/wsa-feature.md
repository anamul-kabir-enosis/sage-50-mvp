---
description: Run the end-to-end wsa-feature agentic workflow for one GitHub issue (WSA-nn) — intake, spec, plan, tasks, TDD implementation, reviews, PR.
argument-hint: <#issue|WSA-nn> [risk:low|medium|high] [tdd:wave|canonical] [grill] [resume]
model: sonnet
---

# WSA Feature Workflow

Read and execute [workflow/wsa-feature-run.md](../workflow/wsa-feature-run.md). That file holds the orchestrator logic. `.agent/skills/wsa-feature-run/SKILL.md` is only a manual wrapper.

Arguments: `$ARGUMENTS`

- `resume`: skip intake and follow the orchestrator's § Resume.
- Otherwise start with [pre-intake.md](../workflow/pre-intake.md): a dry run, then one approval screen.

When the session does not run on Sonnet, say once, with the approval screen: "Switch this session to Sonnet; the parent only dispatches." Then go on either way.

## Non-negotiable
- **Locations.** FEATURE_DIR is `<repo>/specs/wsa-<nn>-<slug>/`. Code changes happen only in `<repo>/.worktrees/wsa-<nn>-<slug>/`. Never commit `specs/`, `.worktrees/`, `.claude/` or `.scratchpad/`.
- **Parent.** It runs scripts, asks the operator and dispatches workers by the `agent` that `Get-ExecutionUnits.ps1` names. It never runs a phase doc itself and never reads an artifact or a log.
- **Human gates are hard stops.** Gates of one batch are asked in one message. Record the answer with `Complete-Unit.ps1`.
- **Continuous execution** between gates. Stop only at a human gate, a `blocked` envelope, or a failed review.
- **Approvals do not extend.** The approval screen approves the run and its configuration, not spec.md, plan.md or tasks.md. Pushing and opening the PR need their own explicit yes.
- **Never bypass the push checks** (`--no-verify`, hand-edited state).
