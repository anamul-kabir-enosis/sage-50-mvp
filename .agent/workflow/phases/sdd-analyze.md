# sdd-analyze

Run a read-only consistency analysis across spec.md, plan.md, and tasks.md before implementation.

Pipeline step: `execution.analyze`. Remediation happens only in `execution.analyze_fix` after the user approves.

## Inputs
- `FEATURE_DIR`, spec.md, plan.md, tasks.md (all required), acceptance-tests.md.
- `.agent/constitution.md` (authority: a conflict is CRITICAL).
- `workflow.json` → `owned_paths`, `layers`.
- Template: `.agent/workflow/templates/analyze-report-template.md`.

## Output
`FEATURE_DIR/reviews/analyze-YYYY-MM-DD.md`. No other file changes.

## Steps
1. Resolve paths. A missing artifact → return `blocked` and name the phase to run (`sdd-specify`, `sdd-plan`, `sdd-tasks`).
2. Load progressively:
   - spec: overview, FRs, success criteria, stories and scenarios, edge cases, scope.
   - plan: technical context, Constitution Check, project structure, contract changes, verification.
   - tasks: ids, descriptions, phases, `[P]`, tags, file paths.
   - constitution: principle names, MUST statements, conformance table.
3. Build internal models:
   - Requirement inventory keyed by `FR-###`, buildable `SC-###`, and scenario ids `US<n>-AC<m>`.
   - Task coverage map (explicit id or keyword match).
   - Constitution rule set.
4. Run the detection passes. Keep at most 50 findings; summarise the overflow.

| Pass | Category | Looks for |
| --- | --- | --- |
| A | Duplication | Near-duplicate requirements or scenarios |
| B | Ambiguity | Vague adjectives, placeholders (`TODO`, `???`, `<placeholder>`) |
| C | Underspecification | Verbs without measurable outcome; tasks naming files or components absent from the plan |
| D | Constitution | MUST conflicts; missing Constitution Check rows; missing evidence/traceability tasks |
| E | Coverage | Requirements or scenarios with zero tasks; tasks with no requirement; P1 scenarios with no test task |
| F | Inconsistency | Terminology drift; records in plan but not spec; ordering contradictions; TDD order broken |
| G | Ownership | Task file paths outside `owned_paths`; plan contract changes with no contract-change issue named |
| H | Architecture conformance | A task or plan item that implies a forbidden substitute or crosses a layer without the bridge |

5. Assign severity:
   - CRITICAL: constitution MUST violation (D, H), missing core artifact, a P1 requirement with zero coverage, any G finding on product code.
   - HIGH: conflicting requirements, untestable acceptance scenario, ambiguous money/date/session behaviour.
   - MEDIUM: terminology drift, missing non-functional coverage, underspecified edge case.
   - LOW: wording, minor redundancy.
6. Give each finding a stable id: category letter + number (`A1`, `G2`). Rerunning on the same inputs gives the same ids.
7. Write the report from the template: findings table, coverage table, constitution issues, unmapped tasks, metrics (requirements, tasks, coverage %, ambiguity, duplication, critical count).
8. End the report with **Next Actions**:
   - CRITICAL present → resolve before `start_implement`.
   - Only MEDIUM/LOW → may proceed; list suggestions.
   - Name the command: rerun `sdd-specify`/`sdd-plan`, or edit tasks.md to cover `<key>`.

## Orchestrator mode
- Write the full report to the file only.
- Return `blocked` when CRITICAL findings exist. The parent asks the user whether to run `execution.analyze_fix`.
- Do not offer or apply remediation edits yourself.

## Standalone mode
- Run `pwsh -File .agent/workflow/scripts/Get-FeaturePrerequisites.ps1 -RequirePlan -RequireTasks`.
- After the report, ask: "Do you want concrete remediation edits for the top N issues?" Apply nothing until the user approves.

## Return envelope
```text
status: pass | blocked
phase_completed: execution.analyze
critical_gaps: [CRITICAL finding ids with one-line summaries]
artifacts_touched: [FEATURE_DIR/reviews/analyze-YYYY-MM-DD.md]
counts: critical=<n> high=<n> medium=<n> low=<n>
coverage: <percent>
```

## Next
`execution.analyze_fix` (evaluate-and-refine with `evaluate_target: analyze`) when findings need fixing, then `execution.start_implement`.

## Never
- Never modify spec.md, plan.md, or tasks.md in this phase.
- Never invent a missing section; report it.
- Never weaken a constitution principle to resolve a finding.
