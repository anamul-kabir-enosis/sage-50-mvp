# Debugger guide

## 1. Startup trace checkpoints (WSA-03)

The startup chain writes one `[trace] CPnn <place>` line per checkpoint to the launcher log (`%LOCALAPPDATA%\WorkshopAccounting\logs\launcher-<utc>-<pid>.log`). Each checkpoint is also a breakpoint location: set the breakpoint on the line that emits the trace, start the launcher under the debugger, and the log line and the stop agree.

Setup for a mixed-mode session: build `Debug|x86` with `pwsh -File build/build.ps1 -Configuration Debug`, open `out\Debug\Workshop.Launcher.exe` in Visual Studio (Debug > Attach or Open Project/Solution), enable "Enable native code debugging" for managed frames, and load the PDBs from `out\Debug` (the Release build also writes PDBs to `out\Release`). The Debug app needs the x86 debug CRT and MFC DLLs on `PATH` (Visual Studio redist `debug_nonredist\x86`).

| CP | Place | Breakpoint (file:line) | Build | Expected call stack (innermost first) |
| --- | --- | --- | --- | --- |
| CP01 | `Program.Main` | `src/managed/Workshop.Launcher/LauncherRunner.cs:28` | Debug and Release | `LauncherRunner.Run`, `Program.Main` (managed, STA) |
| CP02 | `BridgeHost::Run` | `src/bridge/Workshop.Bridge/BridgeHost.cpp:88` | Debug and Release | `BridgeHost::Run`, managed `LauncherRunner.Run` through the bridge export |
| CP03 | `WsShell_Run` | `src/native/Workshop.Shell/ShellApp.cpp:23` | Debug and Release | `WsShell_Run`, `BridgeHost::Run` (managed to native transition) |
| CP04 | `MainFrame::Open` (window shown) | `src/native/Workshop.Shell/MainFrm.cpp:48` | Debug and Release | `MainFrame::Open`, `WsShell_Run` |
| CP05 | `MainFrame::OnDiagHello` | `src/native/Workshop.Shell/Diagnostics.cpp:33` | Debug only | MFC message-map dispatch (`CWnd::OnCommand`, `AfxCallWndProc`), `MainFrame::OnDiagHello`; reached with Diagnostics > Hello |
| CP06 | `WsBridge_OpenView` | `src/bridge/Workshop.Bridge/ManagedViews.cpp:115` | Debug only | `WsBridge_OpenView`, `MainFrame::OnDiagHello` (native to bridge) |
| CP07 | `HelloViewFactory.Create` | `src/managed/Workshop.Launcher/Diagnostics/HelloViewFactory.cs:22` | Debug only | `HelloViewFactory.Create`, bridge `ViewHost` code, `WsBridge_OpenView` (bridge to managed) |
| CP08 | `HelloForm` button click | `src/managed/Workshop.Launcher/Diagnostics/HelloForm.cs:93` | Debug only | `HelloForm` click handler, WinForms `Button.OnClick`, message pump; reached with the "Call native" button |
| CP09 | `NativeTaskInvoker::Run` | `src/bridge/Workshop.Bridge/NativeCallbacks.cpp:72` | Debug only | `NativeTaskInvoker::Run`, `HelloForm` click handler (managed to bridge) |
| CP10 | shell `RunTask`, then the message box | `src/native/Workshop.Shell/ShellCallbacks.cpp:90` | Debug only | `RunTask`, `NativeTaskInvoker::Run` (bridge to native); the message box is owned by the main frame |
| CP11 | `MainFrame::OnClose`, then `WsShell_Run` return (exit code) | `src/native/Workshop.Shell/MainFrm.cpp:55` and `src/native/Workshop.Shell/ShellApp.cpp:47` | Debug and Release | `MainFrame::OnClose` (message dispatch), then `WsShell_Run` returning to `BridgeHost::Run`; the log ends with `shell-exit code=0` |

CP11 writes two lines (`MainFrame::OnClose`, then `WsShell_Run return`); both carry the number CP11.

### Debug trace (CP01 to CP11)

1. Start the Debug launcher with breakpoints on all rows, or without breakpoints and read the log.
2. Choose Diagnostics > Hello (CP05 to CP07), press "Call native" (CP08 to CP10), press OK on the message box, close the Hello form, then close the main window (CP11).
3. The log lists CP01 to CP11 in ascending order. The recorded run is `docs/evidence/WSA-03/debug-trace.log`; `CheckpointOrderTests` asserts the order.

### Release trace (CP01 to CP04 and CP11)

Release has no Diagnostics menu, Hello form or message box (spec delta D-6), so CP05 to CP10 do not exist there. Build `Release|x86`, launch, wait for the window (CP01 to CP04), close it (CP11). The recorded run is `docs/evidence/WSA-03/release-trace.log`.

### Self-test

`Workshop.Launcher.exe --diagnostics-selftest` (Debug) drives the Hello round trip without UI and exits 0. It writes CP01 to CP04, CP06, CP07, CP09, CP10 and CP11 (CP05 and CP08 need the menu command and the button click, which the self-test calls directly). Retained log: `docs/evidence/WSA-03/selftest.log`.

## 2. COM session-status checkpoints (WSA-04)

The session-status service writes one `[trace] COMn <place>` line per checkpoint to the launcher log. As in section 1, set the breakpoint on the line that emits the trace. The mixed-mode setup is the one of section 1.

| CP | Place | Breakpoint (file:line) | Build | Expected call stack (innermost first) |
| --- | --- | --- | --- | --- |
| COM1 | Registration of the class factory | `src/managed/Workshop.ComServices/SessionStatusHost.cs:39` | Debug and Release | `SessionStatusHost.Start` (two overloads), `SessionStatusBridge::Start`, `ComHost.Run`, `LauncherRunner.Run`, `Program.Main` (managed, STA) |
| COM2 | Native status command | `src/native/Workshop.Shell/CmdSession.cpp:33` | Debug and Release | `CmdSession::OnSessionStatus`, `wsa::shell::cmd::CompanySessionStatus`, `MainFrame::OnStubCommand`, MFC message-map dispatch and message pump, `WsShell_Run`, `BridgeHost::Run`, the `LauncherRunner.Run` lambda, `ComHost.Run`, `LauncherRunner.Run`, `Program.Main` |
| COM3 | Managed state query | `src/managed/Workshop.ComServices/SessionStatusService.cs:34` | Debug and Release | `SessionStatusService.GetState`, native to managed COM transition, `CmdSession::OnSessionStatus`, then the frames of COM2 |
| COM4 | Revocation of the class factory | `src/managed/Workshop.ComServices/SessionStatusHost.cs:68` | Debug and Release | `SessionStatusHost.Stop`, `SessionStatusBridge::Stop`, `ComHost.Run`, `LauncherRunner.Run`, `Program.Main` |

The launcher runs the shell inside `ComHost.Run`, so the call stacks of CP02 and CP03 also show the `LauncherRunner.Run` lambda and `ComHost.Run` below `BridgeHost::Run`.

### Status check trace (COM1 to COM4)

1. Build `Debug|x86`, open `out\Debug\Workshop.Launcher.exe` in Visual Studio with native code debugging enabled and set the four breakpoints.
2. Start debugging. Execution stops at COM1 before the main window appears; continue.
3. Choose Company > Session status. Execution stops at COM2, then at COM3; continue and press OK on the message box (`Session status: No company`).
4. Choose Company > Exit. Execution stops at COM4; continue until the process ends.

The log lists COM1 to COM4 in this order. To see that the instance was released, choose Diagnostics > Session counters (Debug only) before the exit: after one status check the log shows `com counters activations=1 releases=1 instances=0`.
