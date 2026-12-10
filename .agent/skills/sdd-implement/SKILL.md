---
name: sdd-implement
description: Execute tasks.md for a WSA feature batch by batch with TDD, marking tasks done and committing per wave. Manual invocation only; the wsa-feature-run orchestrator dispatches the phase doc directly.
disable-model-invocation: true
---

# SDD Implement

Manual-invocation wrapper — read and follow [workflow/phases/sdd-implement.md](../../workflow/phases/sdd-implement.md). Pass `$ARGUMENTS` through unchanged.

Resolve FEATURE_DIR with `pwsh -File .agent/workflow/scripts/Get-FeaturePrerequisites.ps1 -PathsOnly` when no context pack is given.
