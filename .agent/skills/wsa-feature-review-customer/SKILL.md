---
name: wsa-feature-review-customer
description: Run the customer review gate: success and/or support reviewers per policy, merged into GO or NO-GO. Manual invocation only; the wsa-feature-run orchestrator dispatches the phase doc directly.
disable-model-invocation: true
---

# WSA Feature Review Customer

Manual-invocation wrapper — read and follow [workflow/phases/wsa-feature-review-customer.md](../../workflow/phases/wsa-feature-review-customer.md). Pass `$ARGUMENTS` through unchanged.

Resolve FEATURE_DIR with `pwsh -File .agent/workflow/scripts/Get-FeaturePrerequisites.ps1 -PathsOnly` when no context pack is given.
