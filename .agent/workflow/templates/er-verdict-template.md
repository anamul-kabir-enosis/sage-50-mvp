<!-- FEATURE_DIR/reviews/er-<artifact-stem>-<NN>.md  (e.g. er-spec-01.md, er-plan-02.md, er-tasks-01.md, er-code-03.md) -->
<!-- "Required changes" lines are machine-parsed by Test-ErProgress.ps1: ^\d+\.\s*\[(critical|important|minor)\]\s*(.+)$ -->

## Verdict

**Status**: [approved | needs_refinement | rewrite_required | blocked]
**Iteration**: [N] of [max] | **Artifact**: `[path]` ([sha12]) | **Summary**: [one sentence]

## Rubric

<!-- Base section + layer extensions + ui extension from .agent/workflow/rubrics.md -->
| Criterion | Result | Evidence |
| --- | --- | --- |
| S1 | pass / partial / fail | [spec § / id / file:line / command output] |

## Required changes

1. [critical] [Action tied to a criterion, e.g. "P2: plan posts from managed code — move to the posting DLL"]
2. [important] [Action]
3. [minor] [Action]

## Preserve

- [Parts that pass and must not regress]

## Verification evidence *(code only)*

- build: [pass | fail] — `[command]`
- tests: [pass | fail] — `[command]` — [n passed / n failed]
