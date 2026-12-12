# Release trace notes (T092, US4-AC2 narrowed by D-6, FR-013, SC-002)

Build: Release|x86 with PDBs, `out\Release\Workshop.Launcher.exe` (built by the US3 wave verify; unchanged by this wave). Release has no Diagnostics menu, Hello form or message box (D-6), so the trace is CP01 to CP04 and CP11.

## What was captured
- `release-trace.log`: real launcher log of one Release run (`launcher-20261211-210045-2116.log`), unedited: CP01, CP02, CP03, CP04, `main-window-shown`, CP11 (`MainFrame::OnClose`), CP11 (`WsShell_Run return`), `shell-exit code=0`. No CP05 to CP10 lines, as D-6 expects.
- `screenshots/cp04-Release-main-window.png`: the window shown at CP04. Same capture method as in `debug-trace-notes.md`; the run was driven by waiting for the window and calling `CloseMainWindow`.

## What could not be captured
- No debugger was available, so there are no call-stack screenshots for CP01 to CP04 or CP11 in Release. Release PDB presence is covered by the build verify, not by a debugger session. Expected stacks are in `docs/debugger-guide.md` (unverified against a live stack).
