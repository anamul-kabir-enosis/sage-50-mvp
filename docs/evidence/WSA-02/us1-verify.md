# US1 verify (T028)

Toolchain: Build Tools 2022 MSBuild 17.14, v142 14.29.30133, Pester 6.2.0, vstest 17.14. T001/T002 waived by the operator (no contract-change issues).

## RED vs HEAD baseline
The new US1 tests (T020..T022) were written against the committed skeleton at HEAD a36538c (`build.ps1`, `BuildCommon.ps1`, `Directory.Build.*`, `versions.props` were skeletons). Against that HEAD the fast run failed on assertion, not on build errors: `Preflight_MissingComponent_NamesComponentAndExitsWithCode2` (expected exit 2, got 1), `NativeProjects_Configured_CompileAtWarningLevel4AndManagedTreatWarningsAsErrors` (no `<WarningLevel>Level4</WarningLevel>` in the skeleton props), `Packages_Referenced_PinnedInVersionsPropsWithOneLockFilePerManagedProject` (no `NUnit3TestAdapterVersion`). The Slow tests need `build.ps1` to build, which the HEAD skeleton cannot do (exit 1), so they fail there by construction. See also `docs/evidence/WSA-02/red-baseline.md`.

## GREEN
1. `pwsh -File build/tests/Invoke-BuildTests.ps1 -SkipSlow -Tag US1,Guard` -> 6 passed, 0 failed.
2. `pwsh -File build/tests/Invoke-BuildTests.ps1 -Tag US1,Guard` (with Slow) -> 14 passed, 0 failed, 2 not run (US2 tests, outside the tag set).
3. `pwsh -File build/build.ps1 -Configuration Debug -Clean` -> exit 0, 0 warnings, 0 errors.
4. `pwsh -File build/build.ps1 -Configuration Release` -> exit 0, 0 warnings, 0 errors.

## Fixes made while verifying
- `Invoke-BuildTests.ps1`: `-Tag US1,Guard` through `pwsh -File` arrives as one string; it is now split on commas.
- `Invoke-VstestRun`: vstest exits 1 with "No test matches the given testcase filter" when an assembly has zero matching tests; that is now treated as success (spec: zero tests passes). Real failures still return non-zero.
- Stale Phase 1 outputs under `src/**/bin`, `Debug`, `Release` (built before `Directory.Build.props` existed) were deleted; they are ignored files. After that FR-004 ("no binary beside the sources") passes.
