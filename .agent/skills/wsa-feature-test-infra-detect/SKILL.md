---
name: wsa-feature-test-infra-detect
description: Detect the test tiers, projects and commands for a WSA feature and write test-profile.md. Manual invocation only; the wsa-feature-run orchestrator dispatches the phase doc directly.
disable-model-invocation: true
---

# WSA Feature Test Infra Detect

Manual-invocation wrapper — read and follow [workflow/phases/wsa-feature-test-infra-detect.md](../../workflow/phases/wsa-feature-test-infra-detect.md). Pass `$ARGUMENTS` through unchanged.

Resolve FEATURE_DIR with `pwsh -File .agent/workflow/scripts/Get-FeaturePrerequisites.ps1 -PathsOnly` when no context pack is given.
