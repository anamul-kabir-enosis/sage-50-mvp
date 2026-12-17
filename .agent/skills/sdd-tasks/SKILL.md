---
name: sdd-tasks
description: Map a WSA feature's scenarios to named tests (acceptance-tests.md) and generate the dependency-ordered, TDD-ordered tasks.md from spec and plan. Manual invocation only; the wsa-feature-run orchestrator dispatches the phase doc directly.
disable-model-invocation: true
---

# SDD Tasks

Manual-invocation wrapper — read and follow [workflow/phases/sdd-tasks.md](../../workflow/phases/sdd-tasks.md). Pass `$ARGUMENTS` through unchanged.

Resolve FEATURE_DIR with `pwsh -File .agent/workflow/scripts/Get-FeaturePrerequisites.ps1 -PathsOnly` when no context pack is given.
