# WSA-02 US4 verify

Tasks: T037..T042 (US4-AC1, US4-AC2, US4-AC3; FR-007, FR-015, FR-016). T043 is blocked until a pull request run exists.

## RED (before T039..T042)
`pwsh -File build/tests/Invoke-BuildTests.ps1 -Tag US4` -> 3 failed on assertion, 1 passed (docs/evidence/WSA-02/us4-red.txt).
- `Restore_LockFileDrift_FailsNamingTheOutOfDateLockFile`: stub returned an empty message.
- `Workflow_PullRequest_BuildsDebugAndReleaseAndUploadsLauncherAndPdbs`: no `RestoreLockedMode: true`.
- `Workflow_MissingComponents_AreInstalledBeforeBuildAndCheckResultIsRecordedInAdr`: ADR had no check-result section.

## GREEN
`pwsh -File build/tests/Invoke-BuildTests.ps1 -SkipSlow -Tag US1,US2,US3,US4,Guard` -> Tests Passed: 12, Failed: 0 (docs/evidence/WSA-02/us4-green.txt).
`pwsh -File build/build.ps1 -Configuration Debug` (modified restore step) -> exit 0, 0 warnings, 0 errors.

## Pending
T043: CI run URL, artifact listing and component check output need a real pull request run; the ADR check-result section holds "pending first run".
