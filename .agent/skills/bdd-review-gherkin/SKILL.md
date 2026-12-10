---
name: bdd-review-gherkin
description: Review Gherkin scenarios in spec.md, acceptance-tests.md or a .feature file against the project Gherkin conventions and return a table of problems with rewrites. Use when asked to review, critique, audit or fix Gherkin scenarios, or to remove UI detail from them.
---

# BDD Review Gherkin

Check Gherkin scenarios against the conventions and return findings with rewrites.

## When to use
- Scenarios in spec.md, acceptance-tests.md or a `.feature` file need review.
- Companion: `bdd-write-gherkin` creates new scenarios. In the pipeline, the QA reviewer (`spec-review-qa`) checks AC-5 with the same rules.

## Inputs
- A file path, or pasted scenarios. Ask when missing.

## Steps
1. Read `.agent/workflow/gherkin-conventions.md`.
2. Read only the named file or scenarios.
3. Check each scenario id: format `US<n>-AC<m>`, unique, and not renumbered.
4. Check each scenario title against rule D1.
5. Check each step against rules S1–S6, F1 and F2.
6. Check the placement rules: no `Feature:` per story in spec.md; `Background:` and `Scenario Outline:` only where the conventions allow them.
7. Write a rewrite for each finding. Keep the original intent.
8. Report the findings in the output format.
9. Apply the rewrites only when the user asks. A spec.md edit after spec_review makes that gate stale; say so.

## Output format
| Location | Rule | Problem | Rewrite |
| --- | --- | --- | --- |
| `<file>:<line>` | `<rule id>` | `<problem>` | `<rewrite>` |

Close with one line: `<n> findings in <m> scenarios`, or `No findings`.

## Done when
- Each step and title was checked against its rules.
- Each finding cites a rule id and a line, and has a rewrite.

## Never
- Never edit the file unless the user asks.
- Never change the intent of a scenario in a rewrite.
- Never renumber scenario ids.
