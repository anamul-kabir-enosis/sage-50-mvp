# US4-AC2: four COM checkpoints in the debugger (manual check, SC-005)

Status: not run. The run and its results are recorded here by task T065.

## Preconditions

- A `Debug|x86` build of this branch (`pwsh -File build/build.ps1 -Configuration Debug`) with the PDBs in `out\Debug`.
- Visual Studio with a mixed-mode session (managed and native code debugging enabled) and the v142 debug CRT and MFC folders on `PATH`.
- Breakpoints on the four rows `COM1` to `COM4` of section 2 of `docs/debugger-guide.md`.

## Steps

One trace is one start, one status check and one exit, with no company open.

1. Start `out\Debug\Workshop.Launcher.exe` under the debugger.
2. When the main window is shown, choose **Company > Session status**.
3. At `COM3`, take a screenshot of the call stack and save it as `com3-call-stack.png` in this folder.
4. Continue, then press **OK** on the message box.
5. Choose **Company > Exit** and continue until the process ends.

## Expected

- Execution stops at `COM1`, `COM2`, `COM3` and `COM4`, once each, in that order.
- The call stack at each stop matches the row of the debugger guide.
- The launcher log holds the four `[trace] COM1` to `[trace] COM4` lines in the same order.
- The message box shows `Session status: No company`.

## Result

| Item | Value |
| --- | --- |
| Date | |
| Visual Studio version | |
| Build and commit | |
| Order of the stops | |
| Call stacks match (COM1, COM2, COM3, COM4) | |
| Call-stack screenshot | |
| Pass or fail | |
