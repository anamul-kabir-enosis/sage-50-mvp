# WSA-02 final verify (T059)

Run from the worktree after dot-sourcing `feature-env.ps1`, Pester 6.2.0, MSBuild 17.14 (Build Tools 2022), toolset v142.

| Check | Command | Result | Log |
| --- | --- | --- | --- |
| Debug clean build | `pwsh -File build/build.ps1 -Configuration Debug -Clean` | exit 0, 0 warnings, 0 errors | `final-build-debug.txt` |
| Release clean build | `pwsh -File build/build.ps1 -Configuration Release -Clean` | exit 0 | `final-build-release.txt` |
| Binary inspection Debug | `pwsh -File build/Test-BuildOutputs.ps1 -Configuration Debug` | exit 0: every binary x86, managed EXE/DLL 32-bit flags, PDBs present | `final-outputs-debug.txt` |
| Binary inspection Release | `pwsh -File build/Test-BuildOutputs.ps1 -Configuration Release` | exit 0 | `final-outputs-release.txt` |
| Full unscoped Pester (incl. Slow, Guard, Polish) | `pwsh -File build/tests/Invoke-BuildTests.ps1` | 32 passed, 0 failed | `final-pester-full.txt` |
| Unit tests, no native-test class exclusion | `pwsh -File build/build.ps1 -Configuration Debug -Test` | exit 0; native 5 of 5 passed (`StubCommandTests`, `SessionCoordinatorTests`, `ResourceIdTests`) | `final-tests-debug.txt` |
| FlaUI under UI lock, owner WSA-02 | `Invoke-UiLock.ps1 -Owner WSA-02 -Command 'pwsh -File build/build.ps1 -Configuration Debug -Test -Integration -Filter "TestCategory=UI&FullyQualifiedName~Shell"'` | 2 of 2 passed (US5-AC1, US5-AC2); 4 consecutive runs green after the fix below | `final-ui.txt` |
| CI run URL | none | Not available: T043 (push and CI run) is pending and nothing was pushed. No URL is recorded. | `operator-actions.md` |

## Findings during the final verify
- T060 (SC-007 guard) converted `Workshop.Bridge`, `Workshop.NativeData`, `Workshop.Posting`, `Workshop.Shell`, `Workshop.Tasks` and `Workshop.Native.Tests` to wildcard `ClCompile` items (`Include="*.cpp"` plus `Update=` for the precompiled-header settings). RED: `us6-guard-red.txt` (real projects had per-file items, fixture passed). GREEN: the Guard test in `final-pester-full.txt`.
- The first full run after the conversion failed to link `Workshop.Shell.dll` (`LNK2005 _DllMain@12` between `mfcs140ud.lib` and `MSVCRTD.lib`): wildcard expansion changed the object order. Fix: `Workshop.Shell.vcxproj` lists `mfcs140ud.lib` (Debug) and `mfcs140u.lib` (Release) first in `AdditionalDependencies`, so linking no longer depends on object order. Both configurations were rebuilt clean afterwards (the logs above).
- `ShellMenuTests` was flaky: the popup opens asynchronously after `Click()` and the first run after a build sometimes found no items. The test now polls up to 5 s (one re-click) and waits 300 ms after Escape.
- AutomationId lookup is still unconfirmed on this ARM64 machine; tests find menu items by caption (see `us5-verify.md`).
