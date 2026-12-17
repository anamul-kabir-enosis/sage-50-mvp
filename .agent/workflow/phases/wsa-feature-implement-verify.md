# WSA Feature — Implement Verify

Run the verify command for the highest `test-impact` tag of a batch, through one script that keeps the log out of the context.

Phase id: `implement.verify`. Two callers:
- the `sdd-implement` worker, for the `red` and `green` runs inside its wave (§ Run only);
- the parent, once, with batch `final`, after `implement.converge` returned `converged`. A code Refiner runs the same final batch after its commit.

## Inputs
| Input | Source |
| --- | --- |
| Paths, ticket key | context pack |
| Batch | `red`, `green` or `final` |
| Tags | `[test-impact:<tag>]` on the tasks of the batch; for `final`, the highest tag in tasks.md |
| Commands | `test-profile.md` § Commands, from [verify-matrix.md](../verify-matrix.md) |

Precedence: `acceptance-full` > `ui-automation` > `integration-db` > `unit-native` = `unit-managed` > `build-only` > `none`. With both unit tags, run both filters, native first, in one command line joined with `&&`.

## Run
```bash
pwsh -NoProfile -File <REPO_ROOT>/.agent/workflow/scripts/Invoke-Verify.ps1 -FeatureDir <FEATURE_DIR> -Batch <batch> -Name <name> -Impact <tag> -Command '<command>'
```
- `-Name` is `<wave>-red`, `<wave>-green`, `refine-<N>` or `final`. The log is `FEATURE_DIR/.scratchpad/verify-<name>.log`.
- `-Command` filters to the classes or areas the batch changed. For `final` it uses the feature filter.
- For `ui-automation` and `acceptance-full`, the command is wrapped in `Invoke-UiLock.ps1 -Owner <ticket_key> -Command '...'`. A lock timeout → `blocked: ui-lock`. Run it in the background: the wait can be 45 minutes.
- The script loads `feature-env.ps1`, runs in the worktree, prints `PASS` or `FAIL` with the error lines, and records `test_session`. Never run the build or tests beside it, and never edit `test_session`.

Read the result:

| Batch | Script result | Status |
| --- | --- | --- |
| `red` | `FAIL`, the build succeeded and **only** the new tests failed, each with its `RED:` or expected message | `pass` |
| `red` | `PASS`, a build error, or an older test failed | `fail` |
| `green`, `final` | `PASS` | `pass` |
| `green`, `final` | `FAIL` | `fail` |

One same-scope fix is allowed for one compiler error with file:line or one failing test. A second failure → `blocked`.

## Final batch
1. `git -C <WORKTREE> status --porcelain --untracked-files=no` must be empty. The script refuses otherwise.
2. Run the script with `-Batch final`. It runs the feature filter in Debug, then builds Release, and records `test_session.final_verify` with the commit it covered. The push checks require that record.
   - A docs-only ticket (`primary_verification` is `none`) uses `-Impact none` without `-Command`.
3. On `PASS`:
   - copy the result files (TRX, XML or the log) to `docs/evidence/<ticket_key>/verify/`. Remove user names, machine names and local paths from copied logs;
   - refresh the rows of `docs/traceability/<ticket_key>.md`: scenario → test → evidence file;
   - run `Test-OwnedPaths.ps1`, then commit only those two paths: `git -C <WORKTREE> commit -m "<ticket_key> - Add verification evidence"`. This commit does not make the final verify stale;
   - `git status --porcelain` must be empty afterwards. Report a leftover in `critical_gaps`; do not commit it.
4. On `FAIL`: change nothing. The parent stops and asks.

## Standalone mode
Take the batch and the task ids from the user. Print the command before running it.

## Return envelope
```text
status: pass | fail | blocked
phase_completed: implement.verify
critical_gaps: [build error file:line | failing tests | ui-lock | db unreachable | leftover files]
artifacts_touched: [docs/evidence/<key>/verify/*, docs/traceability/<key>.md]
impact: <tag>
failed_tests: [Class.Method ...]
log_path: <abs path>
commit: <sha> | none
```

## Never
- Never run an unfiltered suite in a `red` or `green` batch.
- Never run UI tests without the desktop UI lock.
- Never use the shared `wsa_catalog` database. The script loads the feature's own.
