---
name: prepare-workspace
description: Copy the graphify graph of src/ from the main checkout into a WSA feature worktree, update it to the worktree's code and record it in FEATURE_DIR/graphify-scopes.json. Use at intake after workflow_approve, or when resuming a feature whose worktree has no graph.
disable-model-invocation: true
---

# Prepare Workspace

Manual-invocation wrapper — read and follow [workflow/phases/prepare-workspace.md](../../workflow/phases/prepare-workspace.md). Pass `$ARGUMENTS` through unchanged.

Resolve FEATURE_DIR with `pwsh -File .agent/workflow/scripts/Get-FeaturePrerequisites.ps1 -PathsOnly` when no context pack is given.
