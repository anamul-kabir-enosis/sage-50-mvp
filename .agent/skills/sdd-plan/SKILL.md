---
name: sdd-plan
description: Produce plan.md, research.md, data-model.md, contracts/ and quickstart.md for a WSA feature, with the constitution check. Manual invocation only; the wsa-feature-run orchestrator dispatches the phase doc directly.
disable-model-invocation: true
---

# SDD Plan

Manual-invocation wrapper — read and follow [workflow/phases/sdd-plan.md](../../workflow/phases/sdd-plan.md). Pass `$ARGUMENTS` through unchanged.

Resolve FEATURE_DIR with `pwsh -File .agent/workflow/scripts/Get-FeaturePrerequisites.ps1 -PathsOnly` when no context pack is given.
