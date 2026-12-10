---
name: build-msbuild
description: Build the Workshop solution (MFC, C++/CLI, .NET Framework 4.8, x86) with MSBuild v142 through build/build.ps1. Use when the user asks to build, rebuild, compile or restore Workshop.sln or one of its projects, or when a build error (MSB, C/C++ C####, LNK####, CS####) needs diagnosis.
---

# Build MSBuild

Build the x86 mixed-mode Workshop solution through its single build entry point.

## When to use
- "Build", "rebuild", "compile", "restore", or "does it build?" for Workshop.sln or one project.
- A build error needs diagnosis. To run tests after the build, use `test-run`. To launch the app, use `run-desktop-app`.

## Inputs
- Configuration: `Debug` (default) or `Release`. The release gate needs both.
- Worktree root: the feature worktree from `context-pack.md` → `WORKTREE`, or the repo root.

## Steps
1. Change to the worktree root.
2. Dot-source `FEATURE_DIR/feature-env.ps1` when a feature is active.
3. Run `pwsh -File build/build.ps1 -Configuration Debug`. Run it in the background when the build is a full rebuild; it takes minutes.
4. Add `-Clean` only when the user asks for a rebuild, or when stale outputs in `out/<Configuration>/` cause link or load errors.
5. Read the summary. On failure, open the first error only and diagnose it with [Common errors](#common-errors).
6. Repeat for `-Configuration Release` when the change is for review or release.

## Fallback when build/build.ps1 is missing
Use this before WSA-02 lands, or to build one project:

```powershell
$vs = & "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe" -latest -products * -requires Microsoft.Component.MSBuild -property installationPath
$msbuild = Join-Path $vs 'MSBuild\Current\Bin\MSBuild.exe'
& $msbuild Workshop.sln -restore -m -nologo -v:minimal -p:Configuration=Debug -p:Platform=x86
```

- Platform is always `x86` (`Win32` for a single `.vcxproj`). Never build `x64` or `AnyCPU` (constitution Principle I).
- Do not use `dotnet build`. The solution has C++ and C++/CLI projects.
- From Git Bash, prefix `MSYS_NO_PATHCONV=1`, or arguments starting with `/` become paths. Prefer PowerShell.

## Common errors
| Symptom | Cause | Fix |
| --- | --- | --- |
| `MSB8020: The build tools for v142 cannot be found` | VS lacks the MSVC v142 toolset | Install "MSVC v142 x64/x86 build tools" with the VS installer. Do not retarget to v143. |
| `MSB8041: MFC libraries are required` | MFC for v142 not installed | Install "C++ MFC for v142 build tools (x86 & x64)". |
| `C1190` / `MSB8037` in Workshop.Bridge | C++/CLI support for v142 missing | Install "C++/CLI support for v142 build tools". |
| `MSB3644: reference assemblies for .NETFramework,Version=v4.8 not found` | Targeting pack missing | Install the .NET Framework 4.8 targeting pack. |
| `LNK2019` / `LNK2001` | Missing export, wrong calling convention, or a project reference missing | Check `__declspec(dllexport)` macros and project references. Adding a reference needs a `contract-change` issue. |
| `LNK1104: cannot open file '...dll'` | The app or a test host still holds the DLL | Close `Workshop.Launcher.exe` and `testhost*.exe`, then rebuild. |
| `CS0246` after a fresh worktree | NuGet restore did not run | Rerun with `-restore`, or `build.ps1` without `-Clean`. |
| `NU1004` locked-mode restore failure | `packages.lock.json` out of date | Regenerate the lock file only when the ticket owns `build/versions.props`; otherwise open a `contract-change` issue. |
| Warning treated as error in C# | `TreatWarningsAsErrors` | Fix the warning. Do not suppress it. |

## Output format
```text
Build: Debug|x86 pass|fail (mm:ss)  Release|x86 pass|fail|not_run
First error: <file>(<line>): <code> <message> | none
Log: <path to msbuild log or binlog> | none
```

## Done when
- The requested configurations report `pass`, or the first error is reported with its file, line, code and cause.

## Never
- Never change `PlatformToolset`, `Platform` or the target framework to get a build to pass.
- Never delete `out/` or `obj/` folders in the main checkout from a worktree session.
- Never commit `*.binlog` files or build logs, except under `docs/evidence/<WSA-nn>/`.
