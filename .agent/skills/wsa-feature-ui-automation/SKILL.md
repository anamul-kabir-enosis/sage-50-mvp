---
name: wsa-feature-ui-automation
description: Run the FlaUI UI automation for a UI feature under the desktop UI lock and collect screenshots and evidence. Manual invocation only; the wsa-feature-run orchestrator dispatches the phase doc directly.
disable-model-invocation: true
---

# WSA Feature UI Automation

Manual-invocation wrapper — read and follow [workflow/phases/wsa-feature-ui-automation.md](../../workflow/phases/wsa-feature-ui-automation.md). Pass `$ARGUMENTS` through unchanged.

Resolve FEATURE_DIR with `pwsh -File .agent/workflow/scripts/Get-FeaturePrerequisites.ps1 -PathsOnly` when no context pack is given.
