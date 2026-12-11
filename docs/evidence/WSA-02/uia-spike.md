# UIA AutomationId spike (research R1)

Goal: learn which UI Automation properties a classic MFC/Win32 menu item exposes, so the FlaUI tests can find commands by resource ID.

Method: a throwaway Win32 x86 program (v142, menu items with ids 110, 111, 115, a WM_INITMENUPOPUP handler that grays every item except 115) was probed from `System.Windows.Automation` in PowerShell 7 and Windows PowerShell 5.1.

Result: inconclusive. In this session the probe saw the top-level window (`FromHandle`, class `Spike`) but `FindAll(Descendants)` and the raw-view walker returned zero children, so neither the menu bar nor the popup items were visible to UIA. The machine is Windows on ARM64 running x86 binaries under emulation; the cause was not isolated.

Consequence for T016: `ShellMenuTests` finds menu items by caption (`ByName`) and uses `IsEnabled` for the guard check. The resource-ID based lookup in `docs/testing.md` stays the target and is confirmed or corrected against the real shell frame at T054.
