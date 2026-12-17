# sdd-analyze

Check spec.md, plan.md, tasks.md and acceptance-tests.md against each other before implementation, and fix in the same pass what only the task artifacts need.

Pipeline step: `execution.analyze`. It includes the former analyze-fix step. There is no second analysis.

## Inputs
- `FEATURE_DIR`: spec.md, plan.md, tasks.md and acceptance-tests.md (all required).
- `.agent/constitution.md` (authority: a conflict is CRITICAL).
- `workflow.json` → `owned_paths`, `layers`.
- Template: `.agent/workflow/templates/analyze-report-template.md`.

## Outputs
- `FEATURE_DIR/reviews/analyze-YYYY-MM-DD.md`.
- Direct fixes in tasks.md and acceptance-tests.md only.

## Steps
1. Resolve paths. A missing artifact → return `blocked` and name the phase to run.
2. Load by section:
   - spec: FRs, success criteria, scenarios, edge cases, scope;
   - plan: Constitution Check, Project Structure, Contract changes, Verification;
   - tasks: ids, descriptions, phases, tags, paths;
   - constitution: MUST statements and the conformance table.
3. Build the requirement inventory (`FR-###`, buildable `SC-###`, `US<n>-AC<m>`) and the task coverage map.
4. Run the detection passes. Keep at most 50 findings and summarise the overflow.

| Pass | Category | Looks for |
| --- | --- | --- |
| A | Duplication | Near-duplicate requirements or scenarios |
| B | Ambiguity | Vague adjectives, placeholders (`TODO`, `???`, `<placeholder>`) |
| C | Underspecification | Verbs without a measurable outcome; tasks naming files or components absent from the plan |
| D | Constitution | MUST conflicts; missing Constitution Check rows; missing evidence or traceability tasks |
| E | Coverage | Requirements or scenarios with zero tasks; tasks with no requirement; P1 scenarios with no test task; a scenario that is neither a table row nor under `## Not automated` in acceptance-tests.md; a scenario id that spec.md does not define |
| F | Inconsistency | Terminology drift; ordering contradictions; TDD order broken; a missing or wrong test-impact tag |
| G | Ownership | Task paths outside `owned_paths`; plan contract changes with no contract-change issue named |
| H | Architecture conformance | A task or plan item that implies a forbidden substitute or crosses a layer without the bridge |

5. Assign severity:
   - CRITICAL: constitution MUST violation (D, H), missing core artifact, a P1 requirement with zero coverage, any G finding on product code.
   - HIGH: conflicting requirements, untestable scenario, ambiguous money, date or session behaviour.
   - MEDIUM: terminology drift, missing non-functional coverage, underspecified edge case.
   - LOW: wording, minor redundancy.
6. Give each finding a stable id: category letter + number (`A1`, `G2`).
7. **Fix directly** every finding that an edit of tasks.md or acceptance-tests.md settles: coverage, order, tags, scenario links, paths inside `owned_paths`. Add tasks at the end of their phase and renumber only within that phase. Run `Update-ArtifactIndex.ps1` on both files.
8. **Do not fix** a finding that needs a change to spec.md, plan.md, the constitution or `owned_paths`. Write the proposed change, word for word, under `## Needs a decision` in the report.
9. Write the report from the template. Mark each finding `fixed`, `needs decision` or `noted`. The metrics describe the state after the fixes.

## Status
| Situation | Status |
| --- | --- |
| Every CRITICAL and HIGH finding is fixed | `pass` |
| An unfixed HIGH finding, no unfixed CRITICAL | `pass`. List it in `critical_gaps`; it goes to the next gate brief. |
| An unfixed CRITICAL finding | `blocked`, with its id and the proposed change |

After a `blocked`, the parent asks the operator. On a yes, the step is dispatched again with `apply: <ids>`: apply exactly those proposed changes, update the report and return `pass`.

## Standalone mode
Run `pwsh -File .agent/workflow/scripts/Get-FeaturePrerequisites.ps1 -RequirePlan -RequireTasks`. Show the findings and ask before step 7.

## Return envelope
```text
status: pass | blocked
phase_completed: execution.analyze
critical_gaps: [unfixed CRITICAL and HIGH ids with one-line summaries]
artifacts_touched: [FEATURE_DIR/reviews/analyze-YYYY-MM-DD.md, tasks.md, acceptance-tests.md]
counts: critical=<n> high=<n> medium=<n> low=<n>
fixed: <n>
coverage: <percent>
```

## Next
`execution.start_implement`, or `implement.phase` when that gate is off.

## Never
- Never edit spec.md or plan.md without `apply`.
- Never invent a missing section; report it.
- Never weaken a constitution principle to resolve a finding.
