# Testing guide

## Tiers and commands

| Tier | Project | Command |
| --- | --- | --- |
| Build structure | `build/tests` (Pester) | `pwsh -File build/tests/Invoke-BuildTests.ps1 [-SkipSlow]` |
| Native unit | `tests/native/Workshop.Native.Tests` | `pwsh -File build/build.ps1 -Configuration Debug -Test -Filter "FullyQualifiedName~StubCommandTests"` |
| Managed unit | `tests/managed/Workshop.Core.Tests` | `pwsh -File build/build.ps1 -Configuration Debug -Test -Filter "TestCategory=Unit"` |
| UI automation | `tests/managed/Workshop.Acceptance` | under the UI lock, see below |

`build/build.ps1` is a skeleton until WSA-02 task T025. Until then build the native test project directly with MSBuild (`/p:Configuration=Debug /p:Platform=Win32 /p:PlatformToolset=v142`) and run `vstest.console.exe /Platform:x86` on `out/Debug/Workshop.Native.Tests.dll`.

## Filter grammar

All tests run through vstest with `/TestCaseFilter`. Managed and native tests share one grammar: `TestCategory=<value>&FullyQualifiedName~<text>`; `|` means or, `!~` and `!=` negate. Native test names are `Workshop::Native::<Area>::<Class>::<Method>`: filter by class name (`FullyQualifiedName~StubCommandTests`), never by `Shell` or `Ids`.

## UI lock

Only one UI test run per machine at a time:

```powershell
pwsh -File .agent/workflow/scripts/Invoke-UiLock.ps1 -Owner WSA-02 -Command 'pwsh -File build/build.ps1 -Configuration Debug -Test -Integration -Filter "TestCategory=UI&FullyQualifiedName~Shell"'
```

## Control-ID, menu and Name conventions

- MFC controls keep their resource ID (`res/ids_*.h`) as the control ID; menu commands are found by caption (see below). No numeric literal appears in menu, handler or test code.
- WinForms controls are named `<form>_<field>`.
- The shell test host starts the shell through `%WINDIR%\SysWOW64\rundll32.exe out\Debug\Workshop.Shell.dll,WsShell_TestHost` (Debug only). The Debug shell links the debug MFC and CRT DLLs (`mfc140ud.dll`, `vcruntime140d.dll`); `ShellTestHost.cs` adds the Visual Studio `debug_nonredist\x86\Microsoft.VC142.Debug*` folders to the host's `PATH`, so the tests need no machine setup.
- Menu lookup (confirmed against the real shell frame at WSA-02 T054): UIA3 exposes the frame's menu bar and its four top-level items with an empty `AutomationId`; the popup items were found by caption and no id was observed on them. Menu commands are therefore found by caption (`ByName`), and the resource ID table below is the reference for the command ids and the `WM_COMMAND` values. Open a top-level menu with `Click()` (`Invoke()` throws `InvalidOperationException` on a classic menu item), read `IsEnabled` on the items, and close with Escape.
- Dialog and window controls (later tickets) are different: keep their resource ID as the control ID and find them with `ByAutomationId` only after a test confirms it for that control type.
- The menu structure and the text "Not available yet" are taken from issue #3 and are the authoritative wording for later tickets. They live in the shell string table (`IDS_NOT_AVAILABLE_YET`).

## Menu command IDs

| Menu | Caption | ID | Value |
| --- | --- | --- | --- |
| Company | Create | `ID_COMPANY_CREATE` | 110 |
| Company | Open | `ID_COMPANY_OPEN` | 111 |
| Company | Close | `ID_COMPANY_CLOSE` | 112 |
| Company | Switch | `ID_COMPANY_SWITCH` | 113 |
| Company | Session status | `ID_COMPANY_SESSION_STATUS` | 114 |
| Company | Exit | `ID_COMPANY_EXIT` | 115 |
| Maintain | Customers | `ID_MAINTAIN_CUSTOMERS` | 120 |
| Maintain | Vendors | `ID_MAINTAIN_VENDORS` | 121 |
| Maintain | Stock items | `ID_MAINTAIN_STOCK_ITEMS` | 122 |
| Tasks | New sales invoice | `ID_TASKS_NEW_SALES_INVOICE` | 130 |
| Lists | Sales invoices | `ID_LISTS_SALES_INVOICES` | 140 |
| Diagnostics (Debug only) | Hello | `ID_DIAG_HELLO` | 150 |
| Diagnostics (Debug only) | Inject native error | `ID_DIAG_INJECT_ERROR` | 151 |
| Diagnostics (Debug only) | Inject native exception | `ID_DIAG_INJECT_NATIVE_EXCEPTION` | 152 |
| Diagnostics (Debug only) | Self-test | `ID_DIAG_SELFTEST` | 153 |
| Diagnostics (Debug only) | Session counters | `ID_DIAG_SESSION_COUNTERS` | 3000 |

ID ranges: shell 100-1999, company 2000-2999, session 3000-3499, item 5000-5999, invoice 6000-6999 (inclusive). The ID-overlap test is a contract check, not a trainee-visible behaviour.

## Automation identifiers (startup chain)

Menu items are found by caption; WinForms `Name` is the AutomationId (`<form>_<field>`).

| Element | Kind | Locator | Value |
| --- | --- | --- | --- |
| Main window | MFC frame | window title | `Workshop Accounting — No company` (U+2014) |
| Status bar | MFC `CStatusBar` | control id `AFX_IDW_STATUS_BAR`, pane 0 text | `No company` |
| Diagnostics menu | top-level popup, Debug only | caption | `Diagnostics` |
| Hello | menu item `ID_DIAG_HELLO` (150) | caption | `Hello` |
| Inject native error | menu item `ID_DIAG_INJECT_ERROR` (151) | caption | `Inject native error` (code 1001, "Injected native failure") |
| Inject native exception | menu item `ID_DIAG_INJECT_NATIVE_EXCEPTION` (152) | caption | `Inject native exception` |
| Hello form | WinForms form | AutomationId / title | `HelloForm` / `Hello` |
| Native-callback button | default (`AcceptButton`) | AutomationId | `HelloForm_NativeCallbackButton` |
| Raise error button (code 2002) | Debug | AutomationId | `HelloForm_RaiseErrorButton` |
| Raise unexpected exception button | Debug | AutomationId | `HelloForm_RaiseUnexpectedButton` |
| Close button | `CancelButton` | AutomationId | `HelloForm_CloseButton` |
| Native information box | `#32770` dialog | caption, OK button by name | `Workshop Accounting`; text `Native callback received from the Hello form.` |
| Native error box | `#32770` dialog | caption | `Workshop Accounting — Error`; text `Error <code>: <message>` |

Tab order in the Hello form: native-callback, raise-error, raise-unexpected, close.
