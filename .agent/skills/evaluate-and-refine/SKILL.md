---
name: evaluate-and-refine
description: Run the evaluator/refiner loop on a spec, plan, tasks, analyze report or code against the rubrics until approved or stalled. Manual invocation only; the wsa-feature-run orchestrator dispatches the phase doc directly.
disable-model-invocation: true
---

# Evaluate And Refine

Manual-invocation wrapper — read and follow [workflow/phases/evaluate-and-refine.md](../../workflow/phases/evaluate-and-refine.md). Pass `$ARGUMENTS` through unchanged.

Resolve FEATURE_DIR with `pwsh -File .agent/workflow/scripts/Get-FeaturePrerequisites.ps1 -PathsOnly` when no context pack is given.
