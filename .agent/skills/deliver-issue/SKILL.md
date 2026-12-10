---
name: deliver-issue
description: Take a finished WSA ticket over the line — confirm the release gates, open or update the PR with evidence, post the delivery comment with the test note on the issue, and move its label to agent:review. Use when the user asks to deliver, ship, hand over for review, or write the delivery or QA note for a WSA ticket.
disable-model-invocation: true
---

# Deliver Issue

Publish a finished ticket for review: the PR, the evidence, and one delivery comment on the issue.

## When to use
- The wsa-feature pipeline reached `release.open_pr`, or the user says "deliver WSA-nn".
- Not for code review (`pr-review`) or for starting a ticket (`/wsa-feature`).

## Inputs
- The ticket key or issue number. Ask when missing.
- FEATURE_DIR: `<repo>/specs/<branch>/`. Without it, run the pipeline first with `/wsa-feature WSA-nn`.

## Steps
1. Read `FEATURE_DIR/workflow.json` and `workflow-state.json`.
2. Run `pwsh -File .agent/workflow/scripts/Complete-Feature.ps1 -FeatureDir <FEATURE_DIR>` without `-Push`. It checks the gates and owned paths, and writes `pr-body.md`.
3. When `ready` is false, report the problems and stop.
4. Fill the Summary and Architecture conformance sections of `pr-body.md` from spec.md and plan.md.
5. Check for an existing PR: `gh pr list --repo <github_repo> --head <branch> --state all`.
6. Show the PR title, the body, and the delivery comment draft to the user. Wait for a clear yes.
7. Push and open the PR: run `Complete-Feature.ps1 -FeatureDir <FEATURE_DIR> -Push`. When a PR exists, update it with `gh pr edit <n> --body-file <FEATURE_DIR>/pr-body.md` instead.
8. Post one delivery comment on the issue with the [Comment layout](#comment-layout). When a delivery comment exists, edit it instead of posting a second one.
9. Re-read the PR and the issue. Confirm the PR link, the comment, and the `agent:review` label.

## Comment layout
```markdown
## Delivery — WSA-<nn>
- PR: <url>
- Commit: <sha>
- CI: <workflow run url> | not run
- Evidence: docs/evidence/WSA-<nn>/

## Test note
A. **<Area>**
1. <Expected outcome a reviewer can check, with the fictional data>.

## Regression
- <neighbouring behaviour to re-check, by ticket key>
```

## Done when
- The PR exists with `Closes #<issue>`, the delivery comment is on the issue, and the label is `agent:review`.

## Never
- Never push, open a PR, comment, or change labels without the user's explicit yes.
- Never merge the PR.
- Never post a second delivery comment.
