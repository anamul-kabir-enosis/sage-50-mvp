---
name: sdd-specify
description: Write or update spec.md for a WSA feature from its GitHub issue: user stories, Gherkin scenarios, FRs, success criteria, requirements checklist. Manual invocation only; the wsa-feature-run orchestrator dispatches the phase doc directly.
disable-model-invocation: true
---

# SDD Specify

Manual-invocation wrapper — read and follow [workflow/phases/sdd-specify.md](../../workflow/phases/sdd-specify.md). Pass `$ARGUMENTS` through unchanged.

Resolve FEATURE_DIR with `pwsh -File .agent/workflow/scripts/Get-FeaturePrerequisites.ps1 -PathsOnly` when no context pack is given.
