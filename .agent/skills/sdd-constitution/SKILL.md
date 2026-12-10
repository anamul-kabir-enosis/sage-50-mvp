---
name: sdd-constitution
description: Create or amend .agent/constitution.md with a version bump and a sync impact report. Manual invocation only; the wsa-feature-run orchestrator dispatches the phase doc directly.
disable-model-invocation: true
---

# SDD Constitution

Manual-invocation wrapper — read and follow [workflow/phases/sdd-constitution.md](../../workflow/phases/sdd-constitution.md). Pass `$ARGUMENTS` through unchanged.

Resolve FEATURE_DIR with `pwsh -File .agent/workflow/scripts/Get-FeaturePrerequisites.ps1 -PathsOnly` when no context pack is given.
