---
name: test-run
description: Run Workshop tests (NUnit managed unit/integration/UI, MS C++ native unit tests, FlaUI acceptance) at the right scope with build/build.ps1 filters, per-feature PostgreSQL databases and the desktop UI lock. Use when the user asks to run, rerun, filter or debug tests, or to check a test-impact tag.
---

# Test Run

Run the smallest test scope that proves a change, using the verify matrix.

## When to use
- "Run the tests", "run X tests", "is it green?", or a failing test needs a rerun.
- A task's `[test-impact:<tag>]` needs its verify command. Inside the pipeline, `wsa-feature-implement-verify` does this. To fix failures in a loop, use the `run-tests-and-fix-failures` command.

## Inputs
- The test-impact tag, test class, category or area. When missing, ask which tests, or use the highest tag of the changed tasks in tasks.md.
- Worktree root and FEATURE_DIR from `context-pack.md`, when a feature is active.

## Steps
1. Change to the worktree root.
2. When a feature is active, dot-source `FEATURE_DIR/feature-env.ps1`. This keeps the feature on its own databases.
3. Look up the command for the tag in `.agent/workflow/verify-matrix.md`.
4. Fill `-Filter` with the class, area or category under test. Never run the whole suite unfiltered for a single change.
5. For `ui-automation` and `acceptance-full`, wrap the command in `Invoke-UiLock.ps1`. Example: `pwsh -File .agent/workflow/scripts/Invoke-UiLock.ps1 -Owner WSA-14 -Command 'pwsh -File build/build.ps1 -Configuration Debug -Test -Integration -Filter "TestCategory=UI&FullyQualifiedName~ItemDialog"'`.
6. Before an `integration-db` run, check that PostgreSQL 18 is running: `pg_isready`. When it is down, stop and report `blocked: postgres`.
7. Read the results. For each failure, report the test name, the assertion message and the first stack frame in project code.
8. When the pipeline is running, record the command and result in `workflow-state.json` → `test_session` through the verify phase, not by hand.

## Runners (fallback when build/build.ps1 is missing)
| Kind | Runner | Filter syntax |
| --- | --- | --- |
| NUnit (managed) | `nunit3-console.exe <dll> --x86` | `--where "cat == Unit && class =~ ItemValidator"` |
| MS C++ unit tests | `vstest.console.exe <dll> /Platform:x86` | `/TestCaseFilter:"FullyQualifiedName~PostingRules"` |
| NUnit via vstest | `vstest.console.exe <dll> /Platform:x86` with the NUnit3 adapter | `/TestCaseFilter:"TestCategory=Integration"` |

- Locate `vstest.console.exe` with `vswhere -latest -find **\vstest.console.exe`.
- Test DLLs are in `out/<Configuration>/`.
- From Git Bash, prefix `MSYS_NO_PATHCONV=1`. Prefer PowerShell.

## Output format
```text
Tests: <command>
Result: pass | fail  (passed N, failed N, skipped N)
Failures:
- <TestName>: <assertion message> at <file>:<line>
Evidence: <TRX or screenshot path> | none
```

## Done when
- The command, the counts, and every failure with its message are reported.
- UI runs held the UI lock, and their screenshots are saved under `TestResults/`.

## Never
- Never run UI or acceptance tests without the UI lock.
- Never point tests at a database without the `wsa_` prefix, or at another feature's database.
- Never mark a failing test `[Ignore]` or delete it to get a pass.
