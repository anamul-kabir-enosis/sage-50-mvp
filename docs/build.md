# Build guide

Workshop.sln builds for x86 only (`Debug|x86`, `Release|x86`) with MSBuild and the v142 toolset. Never build the solution with `dotnet build`: the native and C++/CLI projects need Visual Studio MSBuild.

## Prerequisites

The single list of required Visual Studio components is `build/required-components.json`. `build/build.ps1` checks every id with `vswhere` before MSBuild runs. There is no hosted CI for WSA-02 (ADR-0002); the build is verified locally.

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

Restore uses locked mode when the `CI` environment variable is set (`RestoreLockedMode`); the nine `packages.lock.json` files are committed. Package versions are pinned in `build/versions.props`. The C++/CLI component is checked by a file probe (`msvcmrt.lib` under the v142 tools) when `vswhere` cannot resolve its id.

## Project map

Sixteen projects, one layer each. The reference lists below are frozen by the WSA-02 project graph; a ticket may add source files to a project it owns, but a new project or a project reference needs a `contract-change` issue.

| Project | Layer | References |
| --- | --- | --- |
| `Workshop.Launcher` | C# .NET Framework 4.8 STA entry | `Workshop.Contracts`, `Workshop.Bridge` |
| `Workshop.Contracts` | managed interfaces and DTOs | none |
| `Workshop.Core` | managed domain rules | `Workshop.Contracts` |
| `Workshop.Data` | managed data access (Npgsql) | `Workshop.Contracts`, `Workshop.Core` |
| `Workshop.ComServices` | COM session-status service | `Workshop.Contracts` |
| `Workshop.UI` | WinForms (customers, vendors, invoice list, accounting view) | `Workshop.Contracts`, `Workshop.Core` |
| `Workshop.Bridge` | C++/CLI mixed-mode bridge | `Workshop.Contracts`, `Workshop.Core`, `Workshop.Data`, `Workshop.ComServices`, `Workshop.UI`, `Workshop.Common` |
| `Workshop.Common` | native shared headers (header-only) | none |
| `Workshop.NativeData` | native COM ADO data access (static library) | `Workshop.Common` |
| `Workshop.Posting` | native posting DLL | `Workshop.Common`, `Workshop.NativeData` |
| `Workshop.Shell` | MFC shell, menu and command stubs | `Workshop.Common`, `Workshop.NativeData`, `Workshop.Tasks`, `Workshop.Bridge` |
| `Workshop.Tasks` | MFC extension DLL for item and invoice windows | `Workshop.Common`, `Workshop.NativeData`, `Workshop.Posting` |
| `Workshop.Core.Tests` | managed unit tests | `Workshop.Core`, `Workshop.Contracts`, `Workshop.ComServices` |
| `Workshop.Data.Tests` | managed integration tests | `Workshop.Data`, `Workshop.Core`, `Workshop.Contracts` |
| `Workshop.Acceptance` | FlaUI UI and acceptance tests | `Workshop.Shell`, `Workshop.Launcher` |
| `Workshop.Native.Tests` | native unit and integration tests | `Workshop.Common`, `Workshop.NativeData`, `Workshop.Posting`, `Workshop.Shell`, `Workshop.Tasks`, `Workshop.Bridge` |
