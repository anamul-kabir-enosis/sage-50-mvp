---
description: Run the scoped Workshop tests, then fix failures one at a time until they pass, staying inside the ticket's owned paths.
argument-hint: [test-impact tag | filter]
---

# Run Tests and Fix Failures

Run the tests for the current change, then fix failures one at a time.

## Steps
1. **Pick the scope.** Use the tag or filter in `$ARGUMENTS`. Otherwise use the highest `[test-impact:<tag>]` among changed tasks in tasks.md. Look up the command in `.agent/workflow/verify-matrix.md`.
2. **Run the tests** with the **`test-run`** skill. Dot-source `FEATURE_DIR/feature-env.ps1` first. Run UI and acceptance tests under `Invoke-UiLock.ps1`.
3. **Classify each failure**:
   - Build error: fix it first with the **`build-msbuild`** skill.
   - New failure caused by the change.
   - Expected RED: a test written ahead of its implementation in a TDD wave. Leave it.
   - Environment: PostgreSQL down, UI lock held, missing fixture. Report it. Do not change code for it.
   - Flaky: it passes on rerun without a change. Report it with both results.
4. **Fix one failure at a time**, the most critical first. Fix the production code, not the assertion, unless the test contradicts the spec.
5. **Rerun** the failing test after each fix, then the scoped suite.
6. **Stop** when the scoped suite passes, or after three attempts on the same failure. Then report it as blocked with the evidence.

## Rules
- Edit only files inside `workflow.json` → `owned_paths`. A fix outside them needs a `contract-change` issue.
- Never delete, skip or `[Ignore]` a test to get a pass.
- Never loosen a money assertion to a tolerance.
- When the cause crosses the native/managed boundary, use the **`mixed-mode-debug-trace`** skill.

## Output
```text
Scope: <command>
Fixed: <test> — <cause> — <file>
Remaining: <test> — <reason> | none
Result: pass | blocked
```
