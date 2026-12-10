---
name: sdd-checklist
description: Write a requirement-quality checklist (unit tests for English) into FEATURE_DIR/checklists/<domain>.md. Manual invocation only; the wsa-feature-run orchestrator dispatches the phase doc directly.
disable-model-invocation: true
---

# SDD Checklist

Manual-invocation wrapper — read and follow [workflow/phases/sdd-checklist.md](../../workflow/phases/sdd-checklist.md). Pass `$ARGUMENTS` through unchanged.

Resolve FEATURE_DIR with `pwsh -File .agent/workflow/scripts/Get-FeaturePrerequisites.ps1 -PathsOnly` when no context pack is given.
