# ADR-0001: Hosting model of the startup chain

## Status

Accepted (spike evidence: `docs/evidence/WSA-03/hosting-proof.txt`)

## Context

Constitution Principle I fixes a .NET Framework 4.8 `[STAThread]` launcher, a C++/CLI bridge and an MFC shell in one x86 process. WSA-03 (FR-011, FR-012) must decide who owns the message loop and how the three layers hand over.

## Decision

The managed launcher calls `Workshop.Bridge.BridgeHost.Run(args)` on its STA main thread. The bridge loads `Workshop.Shell.dll` next to itself with `LoadLibraryW`, resolves `WsShell_Run` with `GetProcAddress` and calls it on the same thread. `WsShell_Run` creates `MainFrame`, shows it and runs `CWinThread::Run` on `theApp` under `AFX_MANAGE_STATE`; the shell owns the loop until the frame is destroyed and returns the exit code. The frame posts the quit message itself (`quitOnClose`), because MFC does not do it for the main window in a DLL context.

Rejected alternatives: `Application.Run` as the shell loop; a second UI thread; a native exe entry; P/Invoke-only or COM-only navigation; an MFC extension DLL.

Fallbacks, in order, used only if this model fails: F1 `WsShell_Run` drives its own MFC pump (`AfxGetThread()->PumpMessage()`) on the launcher STA thread; F2 an exported `WsShell_InitInstance` / `WsShell_ExitInstance` pair with the same pump; F3 operator decision. The spike passed with the primary model; F1 to F3 were not needed.

Boundary contracts: managed to native only through the bridge (`BridgeHost.Run`, later `WsBridge_*`); native to managed only through bridge callbacks; no managed type crosses a native header.

## Consequences

The launcher needs the debug CRT and MFC runtime of the v142 toolset on the loader path in Debug runs. Later waves add the contract types, error translation and the WinForms views on top of this loop; none may start a second loop.

## Ticket

WSA-03 (issue #4).
