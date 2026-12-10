---
name: wsa-feature-implement-verify
description: Run the verify command for the highest test-impact of a completed batch and record the result in workflow-state.json. Manual invocation only; the wsa-feature-run orchestrator dispatches the phase doc directly.
disable-model-invocation: true
---

# WSA Feature Implement Verify

Manual-invocation wrapper — read and follow [workflow/phases/wsa-feature-implement-verify.md](../../workflow/phases/wsa-feature-implement-verify.md). Pass `$ARGUMENTS` through unchanged.

Resolve FEATURE_DIR with `pwsh -File .agent/workflow/scripts/Get-FeaturePrerequisites.ps1 -PathsOnly` when no context pack is given.
