---
name: sdd-review-specs
description: Run the spec review gate: product and QA reviewers in parallel, merged into GO, GO WITH GAPS or NO-GO. Manual invocation only; the wsa-feature-run orchestrator dispatches the phase doc directly.
disable-model-invocation: true
---

# SDD Review Specs

Manual-invocation wrapper — read and follow [workflow/phases/sdd-review-specs.md](../../workflow/phases/sdd-review-specs.md). Pass `$ARGUMENTS` through unchanged.

Resolve FEATURE_DIR with `pwsh -File .agent/workflow/scripts/Get-FeaturePrerequisites.ps1 -PathsOnly` when no context pack is given.
