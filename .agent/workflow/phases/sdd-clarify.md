# sdd-clarify

Find the highest-impact ambiguities in `spec.md`, ask at most 5 targeted questions, and write each answer into the spec.

Pipeline step: `discovery.clarify` (short circuit `discovery-write` after `sdd-specify`). Off when the run uses grilling (`discovery.grill`).

## Purpose
- Reduce rework risk before planning.
- Resolve remaining `[NEEDS CLARIFICATION]` markers and vague terms.

## Inputs
- `FEATURE_DIR`, `FEATURE_SPEC` from the context pack or `Get-FeaturePrerequisites.ps1 -PathsOnly -RequireSpec`.
- `.agent/constitution.md`.
- `FEATURE_DIR/checklists/requirements.md` if it exists.
- Prioritization hints in `$ARGUMENTS`.

## Outputs
- Updated `spec.md`: a `## Clarifications` section with `### Session YYYY-MM-DD` bullets, plus in-place edits.
- Updated `checklists/requirements.md`: checkbox markers only.

## Steps
1. Resolve paths. If spec.md is missing, return `blocked: run sdd-specify`. Never create a spec.
2. Scan the spec and mark each category Clear, Partial, or Missing (internal map):
   - Functional scope and behaviour (goals, out of scope, personas).
   - Domain and data model (records, identity, lifecycle, posting states).
   - Interaction flow (trainee journey, error/empty/busy states).
   - Non-functional (responsiveness, reliability, observability, evidence).
   - Integration (session, COM service, bridge, database dependencies and failure modes).
   - Edge cases (negative stock, duplicate ids, concurrent sessions, rollback).
   - Constraints and trade-offs (constitution, rejected alternatives).
   - Terminology (MVP spec names, no synonyms).
   - Completion signals (Gherkin testability: concrete values, one behaviour each).
   - Placeholders (TODO, vague adjectives such as "robust", "fast", "intuitive").
3. Skip categories where an answer would not change implementation or tests, or belongs in the plan.
4. Build a queue of at most 5 questions, ranked by impact × uncertainty. The markers that specify left come first and count toward the 5. Look a fact up in the MVP spec or the code instead of asking for it. Each must be answerable by:
   - multiple choice with 2–5 exclusive options, or
   - a short answer of 5 words or fewer.
5. Ask the questions (see Asking).
6. After each accepted answer, integrate it:
   - Ensure `## Clarifications` exists just after the overview section, with `### Session YYYY-MM-DD`.
   - Append `- Q: <question> → A: <answer>`.
   - Apply it: functional → Functional Requirements; actor or flow → the user story scenario (keep its `US<n>-AC<m>` id); data → Key Entities; non-functional → Success Criteria as a metric; edge case → a Gherkin scenario; terminology → normalize everywhere.
   - Replace contradicted text. Save the file after each integration.
7. Validate after each write: one bullet per answer, at most 5 asked, no contradictions, only the new headings `## Clarifications` and `### Session …`.
8. Re-validate `checklists/requirements.md` if it exists. Toggle only the markers whose result changed. Record the counts before and after (for example `12/16 → 15/16`).
9. Run `Update-ArtifactIndex.ps1 -Path FEATURE_DIR/spec.md`. When it prints `OVER LIMIT`, shorten the spec (`sdd-specify.md` § Size).

## Asking
Multiple choice:

```markdown
**Recommended:** Option [X] - <one-sentence reason>

| Option | Description |
| --- | --- |
| A | … |
| B | … |
| Short | Provide a different short answer (<=5 words) |

Reply with the option letter, "yes" to accept the recommendation, or your own short answer.
```

Short answer: `**Suggested:** <answer> - <reason>` then "Format: short answer (<=5 words). Reply "yes" to accept."

- Standalone: ask exactly one question at a time. Never reveal later questions.
- Stop when the critical items are resolved, the user says "done", "stop" or "proceed", or 5 questions were asked.
- No question worth asking → report "No critical ambiguities detected worth formal clarification."

## Orchestrator mode
- Write all questions (max 5) to `FEATURE_DIR/.scratchpad/clarify-questions.md`. Return `blocked: awaiting answers` with the count. The parent presents them together and waits. There is one round per run.
- On re-dispatch with answers in `$ARGUMENTS`, integrate them (step 6 onward).
- Record deferred or outstanding items in spec.md `## Assumptions` with an owner, not in chat.

## Standalone mode
Run `pwsh -File .agent/workflow/scripts/Get-FeaturePrerequisites.ps1 -PathsOnly -RequireSpec`, then follow the steps.

## Return envelope
```text
status: pass | blocked
phase_completed: discovery.clarify
critical_gaps: [deferred high-impact items]
artifacts_touched: [FEATURE_DIR/spec.md, FEATURE_DIR/checklists/requirements.md]
questions_asked: <n>
checklist: <before> -> <after>
```

Standalone completion report adds a coverage table: `| Category | Resolved / Deferred / Clear / Outstanding |`.

## Next
`discovery.refine_spec` when enabled, then `discovery.spec_review`.

## Never
- Never ask more than 5 questions in one session.
- Never ask speculative technology questions; the constitution fixes the stack.
- Never change a scenario id.
