# Gherkin conventions

Acceptance scenarios are the shared vocabulary between spec, plan, tasks, tests and evidence.

## Scenario ids
- `US<n>-AC<m>`, for example `US1-AC2`. The same id appears in spec.md, quickstart.md, acceptance-tests.md, tasks.md, the test (as a `[Description]`/`TEST_DESCRIPTION` attribute or the test name suffix), and `docs/traceability/WSA-nn.md`.
- Never renumber an id after spec_review has passed. Deleted scenarios keep their id retired (`~~US1-AC3~~ removed in clarify`).
- Convergence findings and review findings cite scenario ids with the same `US<n>-AC<m>` form, never `US1/AC2`.
- Where an MVP-spec acceptance test applies (T01–T10), add it after the scenario title: `Scenario: US1-AC1 — Post invoice reduces on-hand (T05)`.

## Where Gherkin goes
- **spec.md**: one ```` ```gherkin ```` block per user story. No `Feature:` line per story. Every edge case that has an observable outcome is also a scenario.
- **acceptance-tests.md**: one `Feature:`. `Background:` only when two or more scenarios share the Given. `Scenario Outline` only for data variants.
- **quickstart.md**: validation scenarios refer to spec ids rather than repeating them.
- Not Gherkin: plan.md, data-model.md, contracts/, task bodies, review envelopes, gate files.

## Writing rules
- S1: Declarative. Describe behaviour, not UI mechanics. Avoid click, button, field, textbox, menu item, dialog. Write "the trainee posts the invoice", not "clicks Post".
- S2: One action per `When`. One observable outcome per `Then` (use `And` for a second assertion on the same outcome).
- S3: Concrete fictional values from the MVP spec's reference data (company ALDER, customer C100, vendor V200, item P300, invoice SI-1001, amounts such as 25.00, dates such as 2026-04-04).
- S4: Named personas: *the trainee*, *the instructor*, *the debugger*. Never "the user".
- S5: Money is written with two decimals and dates as ISO `YYYY-MM-DD`.
- S6: The state in `Given` is reachable through fixtures (WSA-07's reset plus the reference-workflow builders). Never "given the database contains …" written as SQL.
- F1: Failure scenarios say what is **not** changed (for example, "And on-hand for P300 is still 8").
- F2: Session scenarios name the company that is open before and after.
- D1: Scenario titles are one sentence and say the outcome, not the steps.
