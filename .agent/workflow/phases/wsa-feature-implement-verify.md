# WSA Feature — Implement Verify

Run the verify command for the highest `test-impact` among the tasks completed in a batch. Record the result in `workflow-state.json` → `test_session`.

Phase id: `implement.verify` (repeatable). Two callers:
- the `sdd-implement` worker follows this doc for its `red` and `green` runs inside each wave;
- the parent dispatches it once with batch `final` after `implement.converge` reports `converged`.

## Inputs

| Input | Source |
| --- | --- |
| `FEATURE_DIR`, `WORKTREE`, `ticket_key` | `context-pack.md` |
| Completed task ids for this batch | Parent prompt |
| Batch kind | `red` (test tasks only, expect failure), `green` (implementation tasks), `final` (end of feature) |
| Tags | `tasks.md` → `[test-impact:<tag>]` on the completed tasks |
| Commands | `test-profile.md` § Commands, which comes from [verify-matrix.md](../verify-matrix.md) |
| Environment | `FEATURE_DIR/feature-env.ps1` |

## Outputs

- `FEATURE_DIR/.scratchpad/verify-<wave>.log` for every run. `<wave>` is `US<n>-red`, `US<n>-green`, or `final`.
- `workflow-state.json` → `test_session.{last_verify_command, last_impact, last_build, db_ready}`.
- Final batch only: copies of the test result files (TRX / XML / log) in `docs/evidence/<ticket_key>/verify/`.

## Precedence

`acceptance-full` > `ui-automation` > `integration-db` > `unit-native` = `unit-managed` > `build-only` > `none`.

When the batch has both `unit-native` and `unit-managed`, run both filters, native first.

## Steps

1. Read the tags of the completed tasks. Pick the highest tag.
2. With `none`: return `pass` and run no command.
3. Change to `WORKTREE`. Dot-source the environment: `. <FEATURE_DIR>/feature-env.ps1`.
4. Build the command from the verify-matrix row for the tag:
   - Set `-Filter` to the classes or areas the batch added or changed. Take them from the task descriptions and acceptance-tests.md.
   - For `final`, use the feature filter from test-profile.md.
5. For `ui-automation` and `acceptance-full`, wrap the command in `Invoke-UiLock.ps1 -Owner <ticket_key> -Command '...'`. If the lock times out, return `blocked` with `critical_gaps: ui-lock held by <owner>`.
6. Run the command. Pipe all output to the scratchpad log.
7. Classify the result:

   | Batch | Exit and output | Status |
   | --- | --- | --- |
   | `red` | Build succeeded and **only** the new tests failed, with their asserted `RED:` or expected message | `pass` (expected RED) |
   | `red` | A build error, or a previously passing test failed | `fail` |
   | `green` / `final` | Exit 0, zero failed tests | `pass` |
   | `green` / `final` | Any failure | `fail` |

8. Deterministic retry, once: if the failure is one compiler error with file:line, or one failing test, report it to the caller as `fail` with the single cause. The caller (the implement worker) may make one same-scope fix and verify again. A second failure → `blocked`.
9. For `final`, also run `build/build.ps1 -Configuration Release`. Record `last_build: "Debug+Release pass"` or the failing configuration.
10. Update `workflow-state.json` → `test_session` with only these keys:
    - `last_verify_command`: the command string, without environment values.
    - `last_impact`.
    - `last_build`.
    - `db_ready`: true when an `integration-db` or higher run reached the database.
11. For `final` with `pass`:
    - Copy the result files into `docs/evidence/<ticket_key>/verify/`.
    - Add or refresh the rows in `docs/traceability/<ticket_key>.md`: scenario → test → evidence file.
    - Commit those two paths only: `Test-OwnedPaths.ps1` must pass, then `git -C <WORKTREE> add -- docs/evidence/<ticket_key>/verify docs/traceability/<ticket_key>.md` and `git -C <WORKTREE> commit -m "<ticket_key> - Add verification evidence"`. Return the sha as `commit`.
    - Check `git -C <WORKTREE> status --porcelain` is empty afterwards. Anything left is a stray build or test output: report it in `critical_gaps` rather than committing it.

## Orchestrator mode

- Chat gets the envelope only, never test output. Point to the log path instead.
- Never edit production code or tests here. For `final`, the parent routes a failure back to `implement.phase`.

## Standalone mode

Accept `-Tasks T012,T013` and the batch kind from the user. Print the command before running it.

## Return envelope

```text
status: pass | fail | blocked
phase_completed: implement.verify
critical_gaps: [build error file:line | ui-lock | db unreachable]
artifacts_touched: [FEATURE_DIR/workflow-state.json, FEATURE_DIR/.scratchpad/verify-<wave>.log, docs/evidence/<key>/verify/* (final only)]
verify_command: <command>
impact: <tag>
batch: red | green | final
failed_tests: [Class.Method ...]
log_path: <abs path>
commit: <sha> | none   (final only)
```

## sdd-implement coordination

The parent gives `sdd-implement` the `tdd_mode`, test-profile.md and acceptance-tests.md:
- `wave`: verify `red` after the story's test tasks, then `green` after its implementation tasks.
- `canonical`: verify `red` after each test task, then `green` after its implementation task, before the next pair.
- After the last story, verify `final`, then run `implement.converge`.

## Never

- Never run an unfiltered suite in a `red` or `green` batch.
- Never run UI tests without the desktop UI lock.
- Never use the shared `wsa_catalog` database. Always use the feature environment.
