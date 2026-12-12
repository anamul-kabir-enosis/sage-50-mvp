# Debug trace notes (T091, US4-AC1, FR-013, SC-002)

Build: Debug|x86, `out\Debug\Workshop.Launcher.exe` (HEAD d369f6f plus this wave's test and docs). Run on 2026-12-11/12 (UTC clock in the log).

## What was captured
- `debug-trace.log`: the real launcher log of one Debug run, copied unedited from `%LOCALAPPDATA%\WorkshopAccounting\logs\launcher-20261211-210038-13548.log`. It holds CP01 to CP11 in ascending order and ends with `shell-exit code=0`. This is the fixture of `CheckpointOrderTests` (RED before, GREEN after).
- `screenshots/cp04-Debug-main-window.png` (CP04), `screenshots/cp06-cp07-hello-form.png` (Hello form open, after CP05 to CP07), `screenshots/cp10-message-box.png` (native message box after CP08 to CP10). Captured with a PowerShell script that grabs the screen rectangle covering the launcher's own windows (System.Drawing CopyFromScreen). Slivers of other windows can show at the edges.

## How the run was driven
UI Automation (System.Windows.Automation) under `Invoke-UiLock.ps1`: wait for the main window, post `WM_COMMAND` 150 (`ID_DIAG_HELLO`, the command the Diagnostics > Hello item sends) to the main window, invoke "Call native" on the Hello form, invoke OK on the message box, then `CloseMainWindow`. Invoking the menu items through UI Automation blocked the menu loop, so the command was posted instead; the handler `MainFrame::OnDiagHello` ran as it does from the menu (CP05 is in the log).

## What could not be captured
- No debugger (Visual Studio debug session, cdb, WinDbg) was available to this automated run, so there are no call-stack screenshots per checkpoint. The expected stacks are in `docs/debugger-guide.md` section 1; they come from reading the code, not from a debugger capture, and are unverified against a live stack (MFC and WinForms frames in particular).
- No screenshots exist for CP01, CP02, CP03, CP05, CP08, CP09 or CP11: those checkpoints are verified only by their log lines. The three screenshots show window state, not stacks.
- Follow-up for a human: attach Visual Studio per the guide and save one stack screenshot per checkpoint to `docs/evidence/WSA-03/screenshots/`.
