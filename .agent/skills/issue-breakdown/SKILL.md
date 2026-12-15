---
name: issue-breakdown
description: Split a large feature, epic or oversized WSA ticket into parallel-safe GitHub issues with WSA keys, owned paths, dependencies, contracts and acceptance criteria, then optionally post them. Use when decomposing work into tickets, splitting a ticket that is too big for one workflow, or planning how many tickets a change needs.
disable-model-invocation: true
---

# Issue Breakdown

Analyse a feature against the code and the MVP spec, then split it into tickets that each run in one wsa-feature workflow without conflicting with the others.

## When to use
- A ticket is too big for one workflow: `bdd-example-mapping` says "split ticket", or a spec has more than about 5 user stories.
- The user asks how many tickets a piece of work needs, or for new follow-up tickets.
- Companion: `create-github-bug` for defects. `deliver-issue` takes a finished ticket to its PR.

## Inputs
- The parent: an issue number, a `WSA-nn` key, or pasted text. Ask when missing.
- Whether to post the new issues to GitHub (default: draft only). Posting needs the user's explicit approval.

## Steps
1. Read the parent: `gh issue view <n> --repo <github_repo> --json title,body,labels`. Read the MVP spec sections that it cites.
2. Find the code that the work touches. Under `src/`, run `graphify query` on the graph first (`.agent/rules/graphify.md`); elsewhere, grep. Then read the matching lines. Name each file you rely on.
3. List the existing ticket keys and their owned paths: `gh issue list --repo <github_repo> --state all --search "[WSA-" --json number,title --limit 200`, then `gh issue view` for any that overlap.
4. Group the work into tickets with the [Ticket rules](#ticket-rules).
5. Assign owned paths per ticket. Two tickets must never own the same file. A shared file gets a named append-only block, or a stub that an earlier ticket creates.
6. Order the tickets and write each dependency as `Depends on: WSA-nn`. Check that the graph has no cycles.
7. Write each ticket with the [Ticket template](#ticket-template). Use the next free `WSA-nn` key.
8. Show the ticket list, the dependency waves, and the ownership table to the user.
9. After the user approves posting, create each issue: `gh issue create --repo <github_repo> --title "[WSA-nn] <title>" --body-file <file> --label <labels>`. Then replace the `WSA-nn` references with `#<number>` in the bodies (`gh issue edit`).

## Ticket rules
- One ticket delivers one independently verifiable behaviour, with its own acceptance tests.
- One ticket stays inside one or two layers when it can. Cross-stack tickets need a reason.
- Shared infrastructure (projects, ID ranges, menus, stubs) goes into an early foundation ticket that later tickets extend.
- A change to another ticket's file is a `contract-change` issue, not a hidden edit.
- Tests, evidence (`docs/evidence/WSA-nn/`) and traceability (`docs/traceability/WSA-nn.md`) are inside the ticket, not separate tickets.
- Each ticket keeps the production architecture (constitution Principle I). Never plan a substitute technology "for now".

## Ticket template
```markdown
> **Spec:** <MVP spec sections and ids> · **Wave:** <n>
> **Depends on:** WSA-nn, … · **Blocks:** WSA-nn, …

## Goal
<one paragraph: who can do what after this ticket>

## Scope
1. <deliverable with file paths>

## Out of scope
<what neighbouring tickets own, by key>

## File ownership
- **Owns:** `<glob>`, `<glob>`
- **Reads:** `<contract files from other tickets>`

## Contracts produced / consumed
<interfaces, IDs, env vars, DB objects>

## Acceptance criteria
- [ ] <observable outcome with concrete data>

## Verification
```powershell
pwsh -File build/build.ps1 -Configuration Debug -Test [-Integration] -Filter "<scope>"
```

## Evidence
`docs/evidence/WSA-nn/` contains <logs, screenshots, TRX>.
```

## Output format
```text
Tickets: <n> (waves: <n>)
| Key | Title | Layers | Depends on | Owns (summary) |
Ownership conflicts: none | <file — tickets>
Posted: no | #<n>… (after approval)
```

## Done when
- Every piece of the parent's scope belongs to exactly one ticket.
- No file is owned by two tickets, and the dependency graph has no cycles.

## Never
- Never post issues, edit issues, or add labels without the user's explicit approval.
- Never reuse an existing `WSA-nn` key.
