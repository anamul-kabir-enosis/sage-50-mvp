---
name: sdd-converge
description: Compare the implemented code with spec, plan and tasks and append remaining work as a Convergence phase in tasks.md. Manual invocation only; the wsa-feature-run orchestrator dispatches the phase doc directly.
disable-model-invocation: true
---

# SDD Converge

Manual-invocation wrapper — read and follow [workflow/phases/sdd-converge.md](../../workflow/phases/sdd-converge.md). Pass `$ARGUMENTS` through unchanged.

Resolve FEATURE_DIR with `pwsh -File .agent/workflow/scripts/Get-FeaturePrerequisites.ps1 -PathsOnly` when no context pack is given.
