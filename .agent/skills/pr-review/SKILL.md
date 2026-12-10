---
name: pr-review
description: Review a WSA branch diff against its base branch or an open GitHub PR, and draft the PR title and description. Use when the user asks for a PR description, a PR review, a diff summary, or to compare branches for a pull request.
disable-model-invocation: true
---

# PR Review

Review a branch diff and draft a PR in the project format.

## When to use
- "Write the PR description", "review this PR", "summarize the diff", or "compare branches".
- Before this skill, `quality-review` runs the pre-commit checks.

## Inputs
- A branch name, or a PR number on the repo in `.agent/workflow/config.json` → `github_repo`.
- Base branch: from `workflow.json` → `base_branch`, else `config.json` → `base_branch`.

## Steps
1. For a PR number, run `gh pr view <n> --repo <github_repo> --json number,title,body,headRefName,baseRefName,files`. Then fetch the head branch.
2. Run these in parallel with `git -C "<worktree>"`:
   - `git log <base>..HEAD --format="%s%n%b"`
   - `git diff <base>...HEAD --stat`
   - `git diff <base>...HEAD`, or focused paths when the diff is large
3. Parse the ticket key from the branch (`wsa-<nn>-…`). Read the issue with `gh issue view`, and read spec.md when FEATURE_DIR exists.
4. Review the diff with the checks below.
5. Draft the title and body by following `.agent/rules/pr-description-format.md`.
6. Show the draft to the user.
7. To post review comments or edit the PR, ask the user first. Post only the text they approved.

## Checks
- Does the diff change behaviour, or only remove dead code?
- Does every P1 scenario in the spec have a test in the diff or in an earlier ticket?
- Are there tests for test-only code (fakes, harness, page objects)? Flag them for removal.
- Is any file outside the ticket's owned paths? Run `Test-OwnedPaths.ps1` when FEATURE_DIR exists.
- Is there any forbidden substitute from the constitution conformance table?
- Are the evidence (`docs/evidence/WSA-nn/`) and traceability (`docs/traceability/WSA-nn.md`) files present?

## Output format
1. **PR title**: `WSA-<nn> - <short title>`.
2. **PR body**: `Closes #<issue>`, Summary, Architecture conformance, Changes (numbered `####` groups by theme), Verification, Evidence, Notes. Unmet or partial acceptance criteria go in Notes.

## Done when
- The title and body follow the PR rule, and every check has an answer.

## Never
- Never post comments, approve, request changes, or merge without the user's explicit approval.
- Never paste the commit log into the body.
