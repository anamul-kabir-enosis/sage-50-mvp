---
name: wsa-feature-acceptance-test-design
description: Map every P1 Gherkin scenario to a test method and file in acceptance-tests.md, optionally scaffolding failing tests. Manual invocation only; the wsa-feature-run orchestrator dispatches the phase doc directly.
disable-model-invocation: true
---

# WSA Feature Acceptance Test Design

Manual-invocation wrapper — read and follow [workflow/phases/wsa-feature-acceptance-test-design.md](../../workflow/phases/wsa-feature-acceptance-test-design.md). Pass `$ARGUMENTS` through unchanged.

Resolve FEATURE_DIR with `pwsh -File .agent/workflow/scripts/Get-FeaturePrerequisites.ps1 -PathsOnly` when no context pack is given.
