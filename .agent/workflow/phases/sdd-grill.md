# sdd-grill

Settle the decisions behind a ticket in one round of questions, before spec.md exists. A decision costs one line here and a rewrite later.

Pipeline step: `discovery.grill`. Optional and off by default. Intake turns it on with `-Grill`, which turns `discovery.clarify` off: the grilling round replaces clarify.

The idea comes from the `grilling` skill in github.com/mattpocock/skills (MIT). This phase is written for this pipeline.

## Inputs
| Input | Source |
| --- | --- |
| `FEATURE_DIR`, `ISSUE`, owned paths, layers | context pack |
| Ticket body | `gh issue view <ISSUE> --repo <config.json github_repo> --json title,body` |
| MVP spec sections | the ids the issue cites, by section |
| Existing code and merged contracts | the graph on the `GRAPH:` line, then grep |
| `.agent/constitution.md` | decisions that are already made |
| `answers` | dispatch prompt, second dispatch only |

## Output
- First dispatch: `FEATURE_DIR/.scratchpad/grill-questions.md`.
- Second dispatch: `FEATURE_DIR/decisions.md`.

## Steps: first dispatch
1. Read the ticket and the cited sections. List every decision that the spec or the plan will have to make.
2. Remove each decision that a fact settles. Look the fact up in the MVP spec, the constitution, the code or a merged contract. Never ask the operator for a fact.
3. Remove each decision that changes neither behaviour, scope, data nor verification.
4. Order the rest so that a decision comes before the ones that depend on it. Keep at most 10.
5. Write the questions, numbered, in this form:

   ```markdown
   **1. <decision in one question>**
   Recommended: <answer> — <reason in one sentence>
   Otherwise: <the realistic alternative, and what it would change>
   ```
6. Add a last section `## Looked up`: one line per fact you settled in step 2, with its source. The operator can correct a wrong one.
7. Return `blocked: awaiting answers`. With no question left after step 3, write decisions.md from the looked-up facts and return `pass`.

## Steps: second dispatch
1. Read `answers`. "ok" or "yes" accepts every recommendation. `3: <text>` replaces the recommendation of question 3.
2. Write `decisions.md`: one numbered line per decision, as `D<n>: <decision> — <reason> (asked | looked up: <source>)`.
3. When an answer opens a new decision, settle it with the recommended default and mark it `(assumed)`. Do not start a second round.
4. Return `pass`.

## Orchestrator mode
The parent shows grill-questions.md as written, waits for the answers, then dispatches this step again with `answers: <reply>`. The envelope is the only chat output.

## Standalone mode
Run `pwsh -File .agent/workflow/scripts/Get-FeaturePrerequisites.ps1 -PathsOnly`. Print the questions and wait for the reply.

## Return envelope
```text
status: pass | blocked
phase_completed: discovery.grill
critical_gaps: [assumed decisions]
artifacts_touched: [FEATURE_DIR/decisions.md]
questions: <n>
```

## Next
`discovery.specify`. It copies the decisions into the `## Clarifications` section of spec.md.

## Never
- Never ask more than 10 questions or run a second round.
- Never ask about a technology the constitution fixes.
- Never write spec.md here.
