---
name: sdd-analyze
description: Run the read-only cross-artifact consistency analysis of spec, plan and tasks and write reviews/analyze-YYYY-MM-DD.md. Manual invocation only; the wsa-feature-run orchestrator dispatches the phase doc directly.
disable-model-invocation: true
---

# SDD Analyze

Manual-invocation wrapper — read and follow [workflow/phases/sdd-analyze.md](../../workflow/phases/sdd-analyze.md). Pass `$ARGUMENTS` through unchanged.

Resolve FEATURE_DIR with `pwsh -File .agent/workflow/scripts/Get-FeaturePrerequisites.ps1 -PathsOnly` when no context pack is given.
