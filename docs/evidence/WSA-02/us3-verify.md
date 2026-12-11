# WSA-02 US3 verify

Tasks: T033..T036 (US3-AC1, FR-018). Toolchain: Build Tools 2022 MSBuild 17.14, v142, Pester 6.2.0.

## RED (before T035)
`pwsh -File build/tests/Invoke-BuildTests.ps1 -Tag US3`: 2 failed, both on assertion.
- `Launcher_MainMethod_HasStaThreadAttribute`: Program.cs `Main` had no `[STAThread]`.
- `ReleaseLauncher_Run_ExitsZeroWithEmptyStderr`: `-RunLauncher` emitted no run result (expected 1, got 0).

## GREEN (after T035)
`pwsh -File build/tests/Invoke-BuildTests.ps1 -Tag US1,US2,US3,Guard` -> Tests Passed: 21, Failed: 0 (exit 0).
`pwsh -File build/Test-BuildOutputs.ps1 -Configuration Release -RunLauncher` -> exit 0; launcher run object: ExitCode 0, empty StdErr.

Note: one earlier GREEN attempt reported `Build_RepeatedWithoutClean_SucceedsWithSameOutputSet` failing while a second, overlapping test run was still active on the same tree; three consecutive Debug builds and the clean rerun above all passed. Do not run two verifies concurrently.
