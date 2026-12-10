---
name: sdd-clarify
description: Ask up to 5 targeted questions that reduce ambiguity in spec.md and write the answers back into the spec. Manual invocation only; the wsa-feature-run orchestrator dispatches the phase doc directly.
disable-model-invocation: true
---

# SDD Clarify

Manual-invocation wrapper — read and follow [workflow/phases/sdd-clarify.md](../../workflow/phases/sdd-clarify.md). Pass `$ARGUMENTS` through unchanged.

Resolve FEATURE_DIR with `pwsh -File .agent/workflow/scripts/Get-FeaturePrerequisites.ps1 -PathsOnly` when no context pack is given.
