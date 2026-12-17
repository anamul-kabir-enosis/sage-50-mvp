# Gherkin conventions

Acceptance scenarios are the shared vocabulary between spec, plan, tasks, tests and evidence.

## Scenario ids
- `US<n>-AC<m>`, for example `US1-AC2`. The same id appears in spec.md, quickstart.md, acceptance-tests.md, tasks.md, the test, and `docs/traceability/WSA-nn.md`.
- spec.md defines every id. No other artifact creates one. A test that proves a requirement with no scenario uses the requirement id (`FR-012`).
- A test carries the id as metadata, never in its name or a comment: NUnit `[Description("US1-AC1")]`, native `TEST_METHOD_ATTRIBUTE(L"Scenario", L"US1-AC1")`, Pester `-Tag 'US1-AC1'`.
- Never renumber an id after spec_review has passed. Deleted scenarios keep their id retired (`~~US1-AC3~~ removed in clarify`).
- Convergence findings and review findings cite scenario ids with the same `US<n>-AC<m>` form, never `US1/AC2`.
- Where an MVP-spec acceptance test applies (T01–T10), add it after the scenario title: `Scenario: US1-AC1 — Posting an invoice reduces on-hand stock (T04)`.

## Where Gherkin goes
Gherkin has one copy, in spec.md. Nothing executes it: it defines the behaviour that the named tests prove.
- **spec.md**: one ```` ```gherkin ```` block per user story. No `Feature:` line. `Background:` only when two or more scenarios of the story share the Given. `Scenario Outline:` only for data variants of one behaviour. Every edge case that has an observable outcome is also a scenario.
- **acceptance-tests.md** and **quickstart.md**: refer to the spec ids. Never repeat the steps.
- **Wave briefs**: `New-WaveBrief.ps1` copies the scenarios of a wave, with their Background, from spec.md.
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
