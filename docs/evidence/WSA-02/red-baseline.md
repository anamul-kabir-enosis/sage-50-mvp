# RED baseline (T019)

Toolchain: Build Tools 2022 MSBuild 17.14, toolset v142 (14.29.30133), Win32, Pester 6.2.0, vstest 17.14 (Build Tools Test Platform), run on Windows ARM64 with x86 emulation.

## Fast Pester run

`pwsh -File build/tests/Invoke-BuildTests.ps1 -SkipSlow` -> Passed 3, Failed 2, NotRun 1 (the Slow test).

| Test | Tag | Result | Failure |
| --- | --- | --- | --- |
| `Preflight_MissingComponent_NamesComponentAndExitsWithCode2` | US1-AC5 | RED (expected) | assertion: expected exit code 2, got 1 (skeleton `build.ps1`) |
| `Solution_Opened_OffersOnlyDebugAndReleaseX86WithWin32AndX86Mappings` | US2-AC1 | RED (expected) | assertion: sln lists `Debug\|Any CPU`, `Debug\|x64`, `Release\|Any CPU`, `Release\|x64` besides the x86 pair |
| `Solution_Loaded_ContainsExactly16ProjectsWithTheContractReferences` | Guard, FR-001 | GREEN | |
| `Projects_Inspected_UseV142Net48AndMsBuildOnly` | Guard, FR-003 | GREEN | |
| `Build_InvalidConfigurationOrPlatformParameter_IsRejected` | Guard, FR-008 | GREEN | |
| `ManagedAssembliesAndExes_Inspected_AllReportX86MachineType` | US2-AC5, Slow | not run (RED only in the full run) | |

## Native tests

Build: `msbuild tests/native/Workshop.Native.Tests/Workshop.Native.Tests.vcxproj /p:Configuration=Debug /p:Platform=Win32 /p:PlatformToolset=v142 -v:q` -> succeeded.
Run: `vstest.console.exe out\Debug\Workshop.Native.Tests.dll /Platform:x86 /TestCaseFilter:"FullyQualifiedName~StubCommandTests|FullyQualifiedName~ResourceIdTests|FullyQualifiedName~SessionCoordinatorTests"` -> 5 run, 5 failed, all on assertion:

| Test | Scenario | Failure message |
| --- | --- | --- |
| `StubCommandTests::NotAvailableYet_EveryStubHandlerInvokedDirectly_ShowsMessageOnce` | US5-AC3 | Expected 1, actual 0 (CompanyCreate shows no message) |
| `StubCommandTests::StubHandler_Invoked_LeavesSessionStateUnchanged` | US5-AC3 | session must start not Ready (placeholder returns true) |
| `ResourceIdTests::Ids_AllHeadersIncludedTogether_StayInReservedRangesWithInclusiveBoundaries` | US5-AC4 | expected 10 registered stub commands, actual 0 |
| `ResourceIdTests::Ids_AllHeadersIncludedTogether_ShareNoValue` | US5-AC4 | expected 10 registered stub commands, actual 0 |
| `SessionCoordinatorTests::IsReady_StubSession_ReturnsFalse` | US5-AC2 (supporting) | stub session must never report Ready |

Environment note: the test DLL links the C runtime statically (`/MTd`, `/MT`). With the dynamic debug CRT the vstest host failed with "Failed to set up the execution context" because `MSVCP140D.dll` and `VCRUNTIME140D.dll` are not on the machine path.

## Not run here

US5-AC1 and US5-AC2 (FlaUI) are RED-confirmed at T054. `ShellMenuTests` build; the `WsShell_TestHost` export exists in the Debug `Workshop.Shell.dll` and is absent from Release (checked with `dumpbin /exports`).
