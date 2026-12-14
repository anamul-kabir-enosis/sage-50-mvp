# WSA-04 refine verify (release.refine_code, iteration 1)

Run on 2026-12-14 on `b59ad2c` plus the refine changes of this commit, after dot-sourcing `feature-env.ps1`.
Test runs held the desktop UI lock (owner WSA-04).

The clean builds and test runs used a temporary copy of the branch (`git archive` of `b59ad2c` plus the changed files), removed
afterwards: a launcher that this run did not start was running from `out/Release` of the worktree and locked it.
The copy is under `%TEMP%`, so each of its builds reports 7 `MSB8029` warnings about that location and no other warning.
The Debug clean build was repeated in the worktree.

| Check | Command | Result |
| --- | --- | --- |
| New counter test, before the fix | `build/build.ps1 -Configuration Debug -Test -Filter "FullyQualifiedName~SessionStatusCountersTests"` | 1 passed, 1 failed (`Add_EarlierInstanceReleased_DropsItBeforeTheNextCount`) |
| Debug clean build, worktree | `build/build.ps1 -Configuration Debug -Clean` | exit 0, 0 warnings, 0 errors |
| Debug clean build, copy | the same | exit 0, 0 errors, 7 `MSB8029` |
| Release clean build, copy | `build/build.ps1 -Configuration Release -Clean` | exit 0, 0 errors, 7 `MSB8029` |
| Feature filter, copy | `build/build.ps1 -Configuration Debug -Test -Integration -Filter "FullyQualifiedName~ComServices\|FullyQualifiedName~SessionStatus\|FullyQualifiedName~Workshop.Acceptance.Com\|FullyQualifiedName~StubCommandTests\|FullyQualifiedName~ShellMenuTests"` | exit 0; 18, 15, 9: 42 passed, 0 failed |
| Regression, Debug, copy | `build/build.ps1 -Configuration Debug -Test -Integration -Filter "TestCategory!=Integration"` | exit 0; 45, 29, 33, 48: 155 passed, 0 failed |
| Regression, Release, copy | the same with `-Configuration Release` | exit 0; 45, 29, 33, 48: 155 passed, 0 failed |
| Build guard tests, fast, worktree | `build/tests/Invoke-BuildTests.ps1 -SkipSlow` | 17 passed, 1 failed, 14 not run; the failure is the `PackagePins.g.cs` one of `final-verify.md` |
