# US5 verify

| Check | Command | Result |
| --- | --- | --- |
| Fast Pester (US1..US5, Guard) | `pwsh -File build/tests/Invoke-BuildTests.ps1 -SkipSlow -Tag US1,US2,US3,US4,US5,Guard` | 16 passed, 0 failed |
| Full Pester incl. Slow (covers T045, T046) | `pwsh -File build/tests/Invoke-BuildTests.ps1 -Tag US1,US2,US3,US4,US5,Guard` | 30 passed, 0 failed (`us5-pester-full.txt`) |
| Native | `pwsh -File build/build.ps1 -Configuration Debug -Test -Filter "FullyQualifiedName~StubCommandTests\|FullyQualifiedName~SessionCoordinatorTests\|FullyQualifiedName~ResourceIdTests"` | 5 total, 5 passed (`us5-native.txt`) |
| FlaUI under UI lock, owner WSA-02 | `Invoke-UiLock.ps1 -Owner WSA-02 -Command 'pwsh -File build/build.ps1 -Configuration Debug -Test -Integration -Filter "TestCategory=UI&FullyQualifiedName~Shell"'` | 2 total, 2 passed: US5-AC1 and US5-AC2 (`us5-ui.txt`) |

## Findings during T054
- `build/build.ps1 -Test` ran only `*.Tests.dll`, so `Workshop.Acceptance.dll` (FlaUI) never ran. It now also runs `Workshop.Acceptance.dll`; the default filter still excludes `UI`.
- The Debug shell needs the debug MFC and CRT DLLs, which are not on `PATH`. `ShellTestHost.cs` adds the Visual Studio `debug_nonredist\x86\Microsoft.VC142.Debug*` folders to the host process.
- The earlier spike (`uia-spike.md`) saw no menu items. With the real shell frame, UIA3 (FlaUI) sees the menu bar and the four top-level items. They carry an empty `AutomationId`; popup items were found by caption, and no `AutomationId` was observed on them. AutomationId lookup for menu commands is therefore NOT confirmed; tests find menu items by caption (`ByName`) and open them with `Click()` because `Invoke()` throws on a classic menu item. The managed `System.Windows.Automation` client still sees only the frame window (menu bar not exposed to it), so the FlaUI UIA3 client is the one that works on this Windows-on-ARM64 machine.
- A Win32 `GetMenu` probe of the running frame confirmed the menu: Company (Create, Open, Close, Switch, Session status, separator, Exit), Maintain, Tasks, Lists with ids 110..115, 120..122, 130, 140; WM_CLOSE ends the host process.
- `ShellTestHost.Dispose` now kills the host by pid (`Application.Attach(Process)` left the `Process` object unusable, which orphaned `rundll32`).
