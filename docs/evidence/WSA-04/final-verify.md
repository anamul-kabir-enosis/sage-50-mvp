# WSA-04 final verify (T068)

Run on 2026-12-14 from the worktree at HEAD `dd44564` (base `d6844d1`), after dot-sourcing `feature-env.ps1`.
MSBuild 17.14, vstest 17.14, Pester 6.2.0, toolset v142, x86. Runs that drive windows held the desktop UI lock (owner WSA-04).
The `WSA_*_PASSWORD` variables of the development database were set in the shell; their values appear in no file here.

Result: **every test run passed; 2 build guard tests failed**. Both also fail on the base commit.

## Runs

| Check | Command | Result | Log in `verify/` |
| --- | --- | --- | --- |
| Debug clean build | `pwsh -File build/build.ps1 -Configuration Debug -Clean` | exit 0, 0 warnings, 0 errors | `build-debug.log` |
| Release clean build | `pwsh -File build/build.ps1 -Configuration Release -Clean` | exit 0, 0 warnings, 0 errors | `build-release.log` |
| Issue #5 tests | `pwsh -File build/build.ps1 -Configuration Debug -Test` | exit 0; Core 28, Data 33, native 48: 109 passed, 0 failed (`Integration`, `UI`, `Acceptance`, `Smoke` excluded by the script) | `debug-test.log` |
| Issue #5 self-test | `out/Debug/Workshop.Launcher.exe --diagnostics-selftest --com` | exit 0, `com selftest passed` | `../selftest-log.txt` |
| Feature filter | `build/build.ps1 -Configuration Debug -Test -Integration -Filter "FullyQualifiedName~ComServices\|FullyQualifiedName~SessionStatus\|FullyQualifiedName~Workshop.Acceptance.Com\|FullyQualifiedName~StubCommandTests\|FullyQualifiedName~ShellMenuTests"` | exit 0; UI 18, Core 14, native 9: 41 passed, 0 failed | `feature-filter.log` |
| Regression, Debug | `build/build.ps1 -Configuration Debug -Test -Integration -Filter "TestCategory!=Integration"` | exit 0; Acceptance 45, Core 28, Data 33, native 48: 154 passed, 0 failed | `regression-debug.log` |
| Regression, Release | the same with `-Configuration Release` | exit 0; 45, 28, 33, 48: 154 passed, 0 failed | `regression-release.log` |
| Build guard tests | `pwsh -File build/tests/Invoke-BuildTests.ps1` | exit 2; 30 passed, **2 failed**, 0 not run | `guard.log`, `guard-pester.xml` |

## Red guard tests

| Test | Failure | On base `d6844d1` |
| --- | --- | --- |
| `ReleaseLauncher_Run_ExitsZeroWithEmptyStderr` | `Workshop.Launcher.exe did not exit within 30 seconds` (`build/Test-BuildOutputs.ps1:137`) | Also red, same message (`base-d6844d1-launcher-guard.log`) |
| `Projects_Inspected_SourcesAreWildcardItemsAndIdHeadersAndReferencesUnchanged` | `Workshop.Data` has the per-file item `PackagePins.g.cs` | Also red, same message (`base-d6844d1-solution-guard.log`) |

The second test stops at its first failed assertion, so its id-range, id-uniqueness and `ContractGraph` assertions did not run
in the committed test. They were run on an uncommitted copy of `build/tests/Solution.Tests.ps1` with two changes: the
repository root is passed in, and the per-file check ignores `PackagePins.g.cs`. That copy **passed** against this branch
(1 passed, 0 failed; `guard-masked-copy.log`). The committed test itself is still red.

The base runs used a temporary worktree of `d6844d1`, removed afterwards.

## Exit and revocation

- `../selftest-log.txt`: registration, the four operations, the probe values, `com exit instances=0 revoked=true`, then
  activation after revocation reporting `0x80040154`.
- `../exit-log.txt`: a normal close after ten status checks, ending `com exit instances=0 revoked=true` and `shell-exit code=0`.

## Not covered here

Operator tasks T065 and T070 are open: US3-AC6 on a standard account, US4-AC2 in the debugger, the COM3 call-stack
screenshot (SC-003) and the observed CP02 and CP03 call stacks. The two logs above come from automated runs.
