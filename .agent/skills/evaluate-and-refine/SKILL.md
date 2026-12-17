---
name: evaluate-and-refine
description: Evaluate a spec, plan, tasks or code against the rubrics with a fresh evaluator, then fix the findings with a fresh refiner (one round, two for high risk). Manual invocation only; the wsa-feature-run orchestrator dispatches the phase doc directly.
disable-model-invocation: true
---

# Evaluate And Refine

Manual-invocation wrapper — read and follow [workflow/phases/evaluate-and-refine.md](../../workflow/phases/evaluate-and-refine.md). Pass `$ARGUMENTS` through unchanged.

Resolve FEATURE_DIR with `pwsh -File .agent/workflow/scripts/Get-FeaturePrerequisites.ps1 -PathsOnly` when no context pack is given.
