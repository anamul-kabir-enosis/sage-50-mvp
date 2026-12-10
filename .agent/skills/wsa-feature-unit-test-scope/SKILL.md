---
name: wsa-feature-unit-test-scope
description: Tag every task in tasks.md with test-impact and enforce the TDD order for the feature tdd_mode. Manual invocation only; the wsa-feature-run orchestrator dispatches the phase doc directly.
disable-model-invocation: true
---

# WSA Feature Unit Test Scope

Manual-invocation wrapper — read and follow [workflow/phases/wsa-feature-unit-test-scope.md](../../workflow/phases/wsa-feature-unit-test-scope.md). Pass `$ARGUMENTS` through unchanged.

Resolve FEATURE_DIR with `pwsh -File .agent/workflow/scripts/Get-FeaturePrerequisites.ps1 -PathsOnly` when no context pack is given.
