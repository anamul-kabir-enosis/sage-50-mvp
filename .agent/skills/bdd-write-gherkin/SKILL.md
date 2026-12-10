---
name: bdd-write-gherkin
description: Write declarative Gherkin scenarios with US<n>-AC<m> ids from agreed examples, following the project Gherkin conventions. Use when asked to write Gherkin, turn agreed examples or the bdd-example-mapping output into scenarios, or draft scenarios for spec.md or acceptance-tests.md.
---

# BDD Write Gherkin

Formulate agreed examples as readable Gherkin that describes behaviour, not implementation.

## When to use
- Agreed examples exist and need writing as scenarios for spec.md or acceptance-tests.md.
- Companions: `bdd-example-mapping` produces the examples. `bdd-review-gherkin` checks the result. `wsa-feature-acceptance-test-design` maps scenarios to tests.

## Inputs
- Agreed examples, such as the output block of `bdd-example-mapping`. Ask for them when missing. Do not invent examples.
- The target: a user story in spec.md, or acceptance-tests.md.

## Steps
1. Read `.agent/workflow/gherkin-conventions.md`.
2. Confirm that the examples came from a discovery conversation. When they did not, say so and suggest `bdd-example-mapping`.
3. For spec.md, write one ```` ```gherkin ```` block per user story with no `Feature:` line. For acceptance-tests.md, write one `Feature:`.
4. Write one scenario per example. Title it `Scenario: US<n>-AC<m> — <one-sentence outcome>`. Add the MVP acceptance test id in parentheses when one applies.
5. Number scenario ids after the last id already in the story. Never renumber existing ids.
6. Write each step by following rules S1–S6 and F1–F2 in the conventions.
7. Check each step with the implementation test: when the step would change because the UI or the database changed, rewrite it.
8. Use `Background:` only when two or more scenarios share the Given. Use `Scenario Outline:` only for data variants.
9. Offer to run `bdd-review-gherkin` on the result.

## Output format
Return the scenarios in a `gherkin` code block. Example:

```gherkin
Scenario: US1-AC1 — Posting an invoice reduces on-hand stock (T05)
  Given company ALDER is open
  And item P300 has 10 on hand
  When the trainee posts invoice SI-1001 for 2 of P300 at 12.50
  Then on-hand for P300 is 8
  And invoice SI-1001 shows a total of 25.00
```

## Done when
- Each example maps to one scenario with a unique `US<n>-AC<m>` id.
- Each scenario title is one sentence.
- No step breaks a rule in the conventions.

## Never
- Never write scenarios before the examples are agreed.
- Never add scenarios that the examples do not support.
- Never write step definitions or test code unless the user asks.
