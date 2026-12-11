# Build guide

Workshop.sln builds for x86 only (`Debug|x86`, `Release|x86`) with MSBuild and the v142 toolset. Never build the solution with `dotnet build`: the native and C++/CLI projects need Visual Studio MSBuild.

## Prerequisites

The single list of required Visual Studio components is `build/required-components.json`. `build/build.ps1` checks every id with `vswhere` before MSBuild runs; the CI workflow reads the same file.

| Component id | Purpose |
| --- | --- |
| `Microsoft.VisualStudio.Component.VC.14.29.16.11.x86.x64` | MSVC v142 x86/x64 build tools |
| `Microsoft.VisualStudio.Component.VC.14.29.16.11.MFC` | MFC for v142 |
| `Microsoft.VisualStudio.Component.VC.14.29.16.11.CLI.Support` | C++/CLI for v142 |
| `Microsoft.VisualStudio.Component.Windows11SDK.22621` | Windows SDK 10.0.22621 |
| `Microsoft.Net.Component.4.8.TargetingPack` | .NET Framework 4.8 targeting pack |
| `Microsoft.NetCore.Component.SDK` | .NET SDK (SDK-style projects, NuGet restore) |
| `Microsoft.VisualStudio.Component.TestTools.BuildTools` | `vstest.console.exe` and the C++ unit test framework |

Also needed: PowerShell 7.2 or later, and Pester 5 or later for the build tests.

## Usage

```powershell
pwsh -File build/build.ps1 -Configuration Debug|Release [-Clean] [-Test] [-Integration] [-Filter <expr>]
```

The full contract is `contracts/build-command.md` of the WSA-02 feature. There is no platform parameter: the script always builds `Platform=x86`. Outputs go to `out/<Configuration>/`, intermediates to `obj/`. Run one build per worktree at a time.

## Build tests

```powershell
pwsh -File build/tests/Invoke-BuildTests.ps1 -SkipSlow          # fast structural checks
pwsh -File build/tests/Invoke-BuildTests.ps1 -Tag US1,Guard     # story-scoped run
pwsh -File build/tests/Invoke-BuildTests.ps1                    # everything, including real builds
```

`-SkipSlow` excludes tests tagged `Slow` (they run a real MSBuild, vstest or launcher). `-Tag` and `-ExcludeTag` pass through to Pester.

## Exit codes

| Code | Meaning |
| --- | --- |
| 0 | Success |
| 1 | Build, restore or test failure |
| 2 | A required component or tool is missing. The message is `Missing Visual Studio component: <id> (<name>). Install it with the Visual Studio Installer, see docs/build.md.` |

Restore uses locked mode when `CI` is set (`RestoreLockedMode`); the nine `packages.lock.json` files are committed. Package versions are pinned in `build/versions.props`. The C++/CLI component is checked by a file probe (`msvcmrt.lib` under the v142 tools) when `vswhere` cannot resolve its id.
