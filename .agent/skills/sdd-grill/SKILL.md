---
name: sdd-grill
description: Settle the open decisions of a WSA ticket in one round of numbered questions with recommended answers, before the spec is written. Manual invocation only; the wsa-feature-run orchestrator dispatches the phase doc directly.
disable-model-invocation: true
---

# SDD Grill

Manual-invocation wrapper — read and follow [workflow/phases/sdd-grill.md](../../workflow/phases/sdd-grill.md). Pass `$ARGUMENTS` through unchanged.

Resolve FEATURE_DIR with `pwsh -File .agent/workflow/scripts/Get-FeaturePrerequisites.ps1 -PathsOnly` when no context pack is given.
