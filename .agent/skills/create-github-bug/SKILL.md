---
name: create-github-bug
description: Draft and, after approval, create a GitHub bug issue for the Workshop MVP with a short trainee-facing description, Gherkin repro scenarios with the actual result, labels and a link to the related WSA ticket. Use when asked to create, log, file or raise a bug or defect.
disable-model-invocation: true
---

# Create GitHub Bug

Create one bug issue on the project repo. Describe the problem for the people who use the app, not for developers.

## When to use
- A failing test, a review finding, or a manual check shows behaviour that differs from the spec.
- Companion: `bdd-write-gherkin` for scenario wording. `mixed-mode-debug-trace` when the cause is unknown.

## Inputs
- The wrong behaviour, with at least one concrete example. Ask for it when missing.
- The related ticket (`WSA-nn` or issue number), when one exists.
- Evidence paths: screenshot, log, TRX. Optional.

## Steps
1. Read `github_repo` from `.agent/workflow/config.json`.
2. Confirm that `gh` works: `gh auth status`. Stop and report when it fails.
3. Search for duplicates: `gh issue list --repo <github_repo> --state open --label bug --search "<symptom words>"`. Report any likely duplicate.
4. Write the title and body with [Body](#body). Save the body to a file in the scratchpad.
5. Show the draft to the user. Wait for a clear yes.
6. Create the issue: `gh issue create --repo <github_repo> --title "<title>" --body-file <file> --label bug [--label <layer label>]`.
7. When a related ticket exists, add a comment on it that links the bug, after the user's approval: `gh issue comment <n> --body "Bug: #<new>"`.
8. Read the issue back with `gh issue view <new>`, and report the link.

## Body
- **Title**: one line. Start with the area, then the symptom. Example: `Invoice posting: on-hand not reduced after second line`.
- **Description**: two sentences at most. State what should happen, then what fails, and who sees it (trainee, instructor, debugger).
- **Repro**: one Gherkin scenario per case in a `gherkin` block, with fictional MVP data. Put one bold `Actual:` line under each scenario. The `Then` steps already state the expected result.
- **Environment**: configuration (Debug or Release x86), commit SHA, PostgreSQL version, and the company DB name.
- **Evidence**: paths or attachments. Never paste connection strings or credentials.
- **Related**: `Related to #<n>` (WSA-nn).
- State only what you checked. Mark guesses as guesses.

## Output format
```text
Created #<n>: <title>
<url>
Labels: <labels>  Related: #<n> | none
```

## Done when
- The issue exists, has a repro with an `Actual:` line, and the link was reported.

## Never
- Never create, edit, or comment on an issue without the user's explicit approval.
- Never include secrets, tokens, or real customer data.
