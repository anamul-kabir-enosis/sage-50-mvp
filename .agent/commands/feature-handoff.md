---
description: Generate the commit message and implementation summary for a finished WSA change, after a quality review.
argument-hint: [WSA-nn]
---

# Feature Handoff

Run the **`quality-review`** skill first, unless a quality pass already ran in this session for the current HEAD.

## Implementation summary
Write a summary with:
- What was implemented, by user story and scenario id (`US<n>-AC<m>`).
- Design approach and architecture decisions, including the layers touched (native, bridge, managed, database).
- Every file changed and why, grouped by layer. All files must be inside the ticket's owned paths.
- Test coverage and results: the verify commands run and their results.
- Follow-up tasks or tech debt, with a proposed ticket or `contract-change` issue where one is needed.

## Commit message
Follow `.agent/rules/commit-message-format.md` and `.agent/rules/feature-branch-format.md`: `WSA-<nn> - <message>`.

Do not commit unless the user asks, or the wsa-feature commit-per-wave policy applies. To pass the work to another session, use the **`handoff`** skill.
