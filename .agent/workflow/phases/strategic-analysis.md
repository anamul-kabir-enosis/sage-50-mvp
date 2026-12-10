# Strategic Analysis

Stress-test one high-stakes design decision:
1. Five independent lenses each analyse the decision.
2. An anonymous cross-evaluation compares them.
3. An executive synthesis gives one recommendation and a concrete first step.

Phase id: `discovery.strategic_analysis`. It is optional and off by default. Turn it on at `workflow_approve` with `Set-PipelineSteps.ps1 -Enable discovery.strategic_analysis` when a trigger applies.

## When to use

Run it when any `run_when_any` trigger in [phases.json](../phases.json) applies:
- Clarify left open trade-offs in spec `## Assumptions`.
- The layer boundary is disputed. For example: a rule in native posting vs managed core, a dialog in MFC vs a WinForms form hosted through the bridge.
- The verification model is contested: `unit-native` vs `integration-db` vs `ui-automation` for the P1 scenarios.
- Build-vs-extend is unresolved in plan.md. For example: a new COM ADO path vs reusing the Npgsql path for a read.

Skip it when there are no open trade-offs and a reference pattern exists in the codebase. Skip it for factual lookups.

## Inputs

- `FEATURE_DIR` from `context-pack.md`.
- spec.md (Assumptions, Clarifications) and plan.md (when present).
- The constitution, above all Principle I and the conformance table. A forbidden substitute is never a valid option.
- The decision framed with [templates/strategic-decision-template.md](../templates/strategic-decision-template.md). All four fields are required before Stage 1:
  - **Core Choice**.
  - **Current Constraints**: timeline wave, owned paths, team capacity, and technical limits such as x86, v142, .NET Framework 4.8 and PostgreSQL 18.
  - **Target Outcome**.
  - **Primary Concerns**.

When a field is missing, take it from the spec. If it is not there, return `blocked` with the question.

## Outputs

`FEATURE_DIR/reviews/strategic-analysis-YYYY-MM-DD.md` with the decision context, the Stage 3 verdict and, on request, an appendix with the Stage 1 and Stage 2 audit trail.

## Steps

1. Frame the decision with the template. Write it to the top of the output file.
2. **Stage 1.** Spawn 5 parallel Task children. Give each child its role, the framed decision and the input paths. Each returns 150–250 words, fully in role, with no compromise view.

   | Role | Lens |
   | --- | --- |
   | Risk Analyst | Failure modes, hidden liabilities, worst case. Examples: a partial post on a bridge exception, a session leak on company switch. |
   | First-Principles Strategist | Core value for the trainee and debugger. Is the production architecture mirrored faithfully (Principle I)? |
   | Growth Architect | Reuse by later tickets (waves 5–8), extension points, a lower cost of future features |
   | Independent Evaluator | Clarity and logic for a reader with no domain bias |
   | Execution Lead | Feasibility inside `owned_paths` and the wave plan: milestones, first steps, dependency tickets |

3. **Stage 2.**
   - Shuffle the five answers into Perspectives A–E and hide the roles.
   - Spawn one child to answer three questions:
     1. Which perspective names the most critical factor, and why?
     2. Which has the largest blind spot?
     3. What variable did all five miss?
4. **Stage 3.** Synthesize, in-session or in one child. Write `### Strategic Synthesis Verdict` with these sections:
   - `#### 1. Core Points of Alignment`
   - `#### 2. Key Strategic Trade-Offs & Disagreements`
   - `#### 3. Uncovered Blind Spots`
   - `#### 4. Final Recommendation`
   - `#### 5. Immediate First Step`
5. Record the recommendation for the next phases:
   - Run `Add-ContextPackDecision.ps1 -Gate strategic_analysis -Text "<one line>"`.
   - When the recommendation changes the spec, add the result to spec `## Assumptions` or `## Clarifications`, citing the report.
6. Run `Sync-WorkflowRevisions.ps1`.

## Orchestrator mode

- The level-2 worker coordinates the children.
- Chat gets the envelope only.
- When the recommendation needs a human choice (two viable options), return `blocked` with the two options in `critical_gaps`.

## Standalone mode

Same stages. Print only the Stage 3 verdict unless the user asks for the audit trail.

## Return envelope

```text
status: pass | blocked
phase_completed: discovery.strategic_analysis
critical_gaps: [open human decision | none]
artifacts_touched: [FEATURE_DIR/reviews/strategic-analysis-YYYY-MM-DD.md, FEATURE_DIR/spec.md]
recommendation: <one line>
```

## Next

`discovery.refine_spec`. The spec changed, so spec gates are re-evaluated.

## Never

- Never reveal the roles before Stage 2.
- Never present one perspective as five.
- Never recommend a forbidden substitute from the constitution's conformance table.
- Never end without a concrete first step.
