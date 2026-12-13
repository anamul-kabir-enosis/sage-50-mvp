# US3-AC6: standard account and no registry entry (manual check, SC-004)

Status: not run. The run and its results are recorded here by task T065.

## Preconditions

- A standard Windows account (not a member of Administrators); the application is started without elevation.
- A Debug or Release build of this branch that the account can read and run. The Debug build also needs the v142 debug CRT and MFC folders on `PATH`.
- Service CLSID: `{80637872-10A1-4E96-97C4-40B6B91BCB8D}`.

## Steps

1. Run `whoami /groups` and note that `BUILTIN\Administrators` is absent or marked for deny only.
2. Before the run, query both 32-bit views. Each query must report that the key was not found.

   ```
   reg query "HKCU\Software\Classes\CLSID\{80637872-10A1-4E96-97C4-40B6B91BCB8D}" /reg:32
   reg query "HKLM\Software\Classes\CLSID\{80637872-10A1-4E96-97C4-40B6B91BCB8D}" /reg:32
   ```

3. Start `Workshop.Launcher.exe`, choose **Company > Session status**, and note the text of the message box.
4. With the application still running, repeat the two queries of step 2.
5. Choose **Company > Exit**, then repeat the two queries of step 2.

## Expected

- The message box shows `Session status: No company`.
- No elevation prompt appears.
- All six queries report that the key was not found.
- The launcher log holds `com registered clsid=...` and `com exit instances=0 revoked=true`.

## Result

| Item | Value |
| --- | --- |
| Date | |
| Windows account type | |
| Build and commit | |
| Message box text | |
| Queries before the run (HKCU, HKLM) | |
| Queries while running (HKCU, HKLM) | |
| Queries after exit (HKCU, HKLM) | |
| Pass or fail | |
