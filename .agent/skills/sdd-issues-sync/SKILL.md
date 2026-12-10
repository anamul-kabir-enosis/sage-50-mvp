---
name: sdd-issues-sync
description: Sync tasks.md tasks or remaining work to GitHub issues linked to the WSA ticket, without duplicates. Manual invocation only; the wsa-feature-run orchestrator dispatches the phase doc directly.
disable-model-invocation: true
---

# SDD Issues Sync

Manual-invocation wrapper — read and follow [workflow/phases/sdd-issues-sync.md](../../workflow/phases/sdd-issues-sync.md). Pass `$ARGUMENTS` through unchanged.

Resolve FEATURE_DIR with `pwsh -File .agent/workflow/scripts/Get-FeaturePrerequisites.ps1 -PathsOnly` when no context pack is given.
