---
name: strategic-analysis
description: Analyze a high-stakes design decision through five independent perspectives, cross-evaluation and a synthesis verdict. Manual invocation only; the wsa-feature-run orchestrator dispatches the phase doc directly.
disable-model-invocation: true
---

# Strategic Analysis

Manual-invocation wrapper — read and follow [workflow/phases/strategic-analysis.md](../../workflow/phases/strategic-analysis.md). Pass `$ARGUMENTS` through unchanged.

Resolve FEATURE_DIR with `pwsh -File .agent/workflow/scripts/Get-FeaturePrerequisites.ps1 -PathsOnly` when no context pack is given.
