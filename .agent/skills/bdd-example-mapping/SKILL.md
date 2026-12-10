---
name: bdd-example-mapping
description: Run a BDD discovery session on one WSA user story with Example Mapping and return open questions, rules and concrete examples. Use when asked to clarify a story or ticket, derive acceptance criteria, run a Three Amigos or discovery workshop, or check whether a ticket is ready.
---

# BDD Example Mapping

Turn one user story into agreed rules, concrete examples and open questions before development starts.

## When to use
- A story or WSA ticket needs acceptance criteria or a scope check.
- The user asks for a discovery workshop, Three Amigos, or Example Mapping.
- Companion: `bdd-write-gherkin` turns the agreed examples into scenarios. In the pipeline, `sdd-clarify` asks the follow-up questions.

## Inputs
- The user story: pasted text, or a GitHub issue (`gh issue view <n> --json title,body`). Ask for it when it is missing.
- Attendees by role (instructor/product owner, developer, tester), when the user wants a facilitation plan.

## Steps
1. Write the story as the yellow card.
2. List each rule (acceptance criterion or constraint) as a blue card. Include the MVP spec ids that the ticket names (CO-, MD-, IN-, AC-, T-).
3. For each rule, list concrete examples as green cards. Follow [Examples](#examples).
4. Record each question that cannot be answered now as a red card. Do not guess answers.
5. Record assumptions, and any new or deferred stories. Name the ticket that owns a deferred story when one exists.
6. Check the size. When the map has many rules or many red cards, recommend splitting the ticket (`issue-breakdown`) or a research spike.
7. Report the map in the output format.

## Examples
- Use the MVP spec's fictional data: company ALDER, customer C100, vendor V200, item P300, invoice SI-1001.
- Use exact amounts with two decimals and ISO dates, for example 25.00 and 2026-04-04.
- Use accounting wording. Leave out UI, MFC, WinForms, SQL and API detail.
- Apply the "imagine it's 1922" test: write as if the ledger were on paper.
- Each example illustrates exactly one rule.
- A rule with no example is unclear. Ask for an example, or mark it red.

## Output format
Put open questions first. The block pastes into the GitHub issue and is the input of `bdd-write-gherkin`.

```text
Story (yellow): WSA-<nn> <story>

Open questions (red):
  - <question> — owner: <role>

Rules and examples:
  Rule 1 (blue): <rule> [<spec id>]
    - Example (green): <concrete example>
  Rule 2 (blue): <rule>
    - Example (green): <concrete example>

Assumptions: <list or none>
New/deferred stories: <list or none>
Verdict: ready | split ticket | needs research
```

End by offering to run `bdd-write-gherkin` on the agreed examples.

## Done when
- Every rule has at least one concrete example, or a red card that says why not.
- No example contains UI or technology wording.
- Every open question has an owner role.
- The verdict is stated.

## Never
- Never invent answers to open questions.
- Never write Gherkin before the examples are agreed.
- Never use real company, customer or product data (constitution Principle VII).
