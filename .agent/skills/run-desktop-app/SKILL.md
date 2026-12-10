---
name: run-desktop-app
description: Build if needed and launch the Workshop Accounting desktop app (Workshop.Launcher.exe, x86) from a feature worktree with its own databases, then check that it started and where its logs are. Use when the user asks to start, run, restart, launch or manually try the app, or to attach a debugger to it.
---

# Run Desktop App

Launch the x86 Workshop app from the current worktree and confirm it is up.

## When to use
- "Run the app", "start it", "restart", "let me try it", or "attach the debugger".
- After a build, to check a UI change by hand. For automated UI checks, use `test-run` with `ui-automation`. For debugging across layers, use `mixed-mode-debug-trace`.

## Inputs
- Configuration: `Debug` (default) or `Release`.
- Optional company code to open: the launcher reserves `--company <code>`.

## Steps
1. Change to the worktree root.
2. Dot-source `FEATURE_DIR/feature-env.ps1` so the app uses the feature catalog `WSA_CATALOG_DB`.
3. Stop any running copy from this worktree: `Get-Process Workshop.Launcher -ErrorAction SilentlyContinue | Where-Object { $_.Path -like "$PWD*" } | Stop-Process`.
4. When sources changed since the last build, build with the `build-msbuild` skill. The running app locks its DLLs, so step 3 comes first.
5. Before UI automation also runs on this machine, check the lock: `pwsh -File .agent/workflow/scripts/Invoke-UiLock.ps1 -Status`. When `held` is true, ask the user before starting the app.
6. Start the app: `$p = Start-Process out/Debug/Workshop.Launcher.exe -PassThru`.
7. Wait up to 15 seconds for the main window: `$p.Refresh(); $p.MainWindowTitle`.
8. When the process exited, read the newest log in `%LOCALAPPDATA%\WorkshopAccounting\logs` and report the first error.
9. Report the PID, window title and log folder.

## Debugging notes
- Attach Visual Studio with debugger type **Mixed (.NET Framework and Native)**. Managed-only or native-only attach misses bridge frames.
- Check the platform with `corflags out/Debug/Workshop.Launcher.exe`. It must show `32BITREQ: 1`.
- A start failure before the MFC frame usually means a missing DLL. Check `out/<Configuration>/` for all project outputs, or run `dumpbin /dependents` on the failing module.

## Output format
```text
App: running | exited (code N)
PID: <pid>  Window: <title>
Logs: %LOCALAPPDATA%\WorkshopAccounting\logs\<file>
First error: <message> | none
```

## Done when
- The main window title is reported, or the exit code and first log error are reported.

## Never
- Never run the app against a database without the `wsa_` prefix.
- Never stop app processes that started from another worktree.
