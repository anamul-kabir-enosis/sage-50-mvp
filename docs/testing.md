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
- Menu lookup (confirmed against the real shell frame at WSA-02 T054): UIA3 exposes the frame's menu bar and its four top-level items with an empty `AutomationId`; the popup items were found by caption and no id was observed on them. Menu commands are therefore found by caption (`ByName`), and the resource ID table below is the reference for the command ids and the `WM_COMMAND` values. Open a top-level menu with `Click()` (`Invoke()` throws `InvalidOperationException` on a classic menu item), read `IsEnabled` on the items, and close with Escape. The acceptance harness does not click menus; see [Acceptance harness](#acceptance-harness).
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

## Acceptance harness

The harness in `tests/managed/Workshop.Acceptance/Harness` starts the real `Workshop.Launcher.exe` from the test output folder, drives it through its windows and ends only the instances its check started.

### Smoke check

Starts the application, opens the Hello diagnostic, closes the application and expects exit code 0. Debug only:

```powershell
pwsh -File .agent/workflow/scripts/Invoke-UiLock.ps1 -Owner WSA-nn -Command 'pwsh -File build/build.ps1 -Configuration Debug -Test -Integration -Filter "TestCategory=Smoke"'
```

The harness's own checks run with the filter `TestCategory=UI&FullyQualifiedName~Harness`.

### Identifier contract

Every ticket that adds a window keeps these identifiers, and every check looks elements up by them:

| Element | Lookup | Rule |
| --- | --- | --- |
| Native dialog control | resource ID (UIA `AutomationId`) | keeps its resource identifier from the ticket's `res/ids_*.h` range; no numeric literal in test code |
| WinForms control | `Name` | `<form>_<field>`, lower case with underscores (`customer_code`, `customer_billing_address`) |
| WinForms input accessible name | never used for lookup | the visible label in plain words ("Customer code") |
| Menu command | caption | top-level caption, then item caption |
| Message box | caption and button name | `#32770` window |

Exception: the Hello diagnostic keeps `HelloForm`, `HelloForm_NativeCallbackButton`, `HelloForm_RaiseErrorButton`, `HelloForm_RaiseUnexpectedButton` and `HelloForm_CloseButton`.

No resource-backed dialog exists yet; the first ticket that adds one proves the resource-ID lookup of `NativeDialog`.

### Adding a UI check

A new check needs no change to the harness. Put the fixture in your ticket's own folder of `Workshop.Acceptance`, derive it from `AcceptanceCheck` and give it `[Category("UI")]`. A check that uses the Diagnostics menu is compiled only in Debug (`#if DEBUG`).

| Step | Call |
| --- | --- |
| Start the application, with arguments and environment if needed | `Scope.Launch(args, environment)` |
| Wait for the main window | `application.WaitForMainWindow()` |
| Read the title and the session state | `main.Title`, `main.SessionState` |
| Choose a menu command | `main.Choose("Maintain", "Customers")` |
| Wait for a WinForms form by `Name` | `main.WaitForManagedForm("CustomerForm")` |
| Reach its controls | `form.Control("customer_code")`, `form.Button("customer_save")` |
| Press a button of a form | `form.Press("customer_save")` |
| Wait for a native dialog or message box by title | `main.WaitForNativeDialog("Workshop Accounting")` |
| Acknowledge it | `dialog.Button("OK").Invoke()`, then `dialog.WaitForClosed()` |

- Every wait ends after 15 seconds with a `HarnessException`.
- Do not use `Click()` or simulated keyboard input: the application may not be in front, so the input can reach another program. `Choose` sends the command of the menu item, and `Press` sends the space bar to the button.
- Do not call `Invoke()` on a WinForms button whose click opens a modal box: the call does not return until the box is closed. Use `Press`.

A screen that several checks use gets a page class in the same folder:

```csharp
internal sealed class CustomerPage : ManagedForm
{
    private CustomerPage(ManagedForm form)
        : base(form.Session, form.Root)
    {
    }

    internal static CustomerPage Open(MainWindow main)
    {
        main.Choose("Maintain", "Customers");
        return new CustomerPage(main.WaitForManagedForm("CustomerForm"));
    }
}
```

The names in this example are illustrative: no customer form exists yet.

### Failure evidence

A failed check keeps `screenshot.png` and one `instance-<pid>.log` per instance under `TestResults/acceptance/<check>-<UTC time>/`. A check that passed but whose application did not exit within 15 seconds of the close request fails too and keeps the same evidence. The screenshot shows the whole screen, including other programs: look at it before you share it or copy it into `docs/evidence/`.

## Fault hooks

A fault point is a named place where a test can make a step fail, wait or block. It exists only where `WSA_TEST_HOOKS` is defined, which the MSBuild property `Test` does: `true` for Debug and `false` otherwise (`/p:Test=true` or `/p:Test=false` overrides it). A Release build has no fault hooks.

### Setting a fault

Set `WSA_FAULTS=point:action[,point:action]` in the environment of the application or of the test process. It is read each time a point is reached.

| Action | Effect |
| --- | --- |
| `fail` | the point reports code 9001 |
| `delay:<ms>` | the point waits that many milliseconds (digits only), then the step goes on |
| `block:<event>` | the point waits for the named manual-reset event; after 30 000 ms without a signal, or when no such event exists as the point is reached, it reports 9001 |

An unknown point, an entry without `:`, an unknown action and a bad or empty argument are ignored. Spaces around an entry are trimmed. For a repeated point the last valid entry wins.

Points: `provision.after_create_db`, `provision.before_ready`, `posting.after_stock_write`, `posting.before_commit`, `item.before_commit`, `open.after_native_connect`, `open.after_managed_connect`, `close.during_critical_write`, `diag.selftest`. Only `diag.selftest` has a call site today. The startup points `launcher.unhandled_error:throw`, `launcher.log_folder_unavailable:fail`, `shell.start_failure:fail` and `view.hello_open_failure:throw` use the same variable and keep their own actions.

A point that has a setting logs `fault <point> side=<native|managed> action=<action> reached`, then `... left` after a delay or a block, and `... code=9001` when it reports the code. Native lines go to the application log. Managed lines go to the sink in `Workshop.Contracts.Testing.FaultPoints.Log`, or to `Trace` when no sink is set.

The self-test (`--diagnostics-selftest`, or Diagnostics > Self-test) reaches `diag.selftest` on both sides and exits with code 12 when either reports 9001. From the menu this ends the application without a message. A delay or block that outlasts the 4000 ms self-test watchdog also ends it with code 12, without a 9001 line.

### Adding a call site

Use one of the point names above and turn the code into the step's own failure.

Native, after `pch.h`:

```cpp
#include "testhooks/FaultPoints.h"

#ifdef WSA_TEST_HOOKS
    if (WSA_FAULT_POINT("posting.before_commit") != 0)
    {
        // roll back and return the failure
    }
#endif
```

Managed (`Reach` throws `InteropException` with code 9001):

```csharp
#if WSA_TEST_HOOKS
            Workshop.Contracts.Testing.FaultPoints.Reach("posting.before_commit");
#endif
```

### Project skills that are out of date

- `.agent/skills/integration-test-planner/SKILL.md` shows the action `throw` with a fault-point name from the list above. The hook ignores it; use `fail`.
- `.agent/skills/postgres-test-db/SKILL.md` expects `tools/reset-fixtures.ps1` to rebuild the catalog. The reset does not create or migrate a catalog.

## Fixture reset

`tools/reset-fixtures.ps1` removes the training fixture databases that a company catalog lists, then their catalog entries. It works on the catalog named by `WSA_CATALOG_DB`, else `wsa_catalog`; `config.json` is not read. The server comes from `WSA_PG_HOST` and `WSA_PG_PORT`, the password of `workshop_provisioner` from `WSA_PROVISIONER_PASSWORD` or the git-ignored `.env`.

**Warning:** a reset without `-Database` removes every listed company that passes the drop rule, without asking. Preview first.

```text
pwsh -File tools/reset-fixtures.ps1 -WhatIf                      # preview, changes nothing
pwsh -File tools/reset-fixtures.ps1 -WhatIf -Database <name>     # preview one database
pwsh -File tools/reset-fixtures.ps1 -Database <name>             # reset one listed database
pwsh -File tools/reset-fixtures.ps1                              # reset to an empty catalog
```

Only a listed database is dropped, and only when its name starts with `wsa_c_` or `wsa_test_`, uses a-z, 0-9 and `_` (at most 63 characters) and is not the catalog of the run. A database in use is reported and keeps its entry; close its connections and run the reset again. Exit code 0: done, nothing to remove, or a preview. Exit code 1: a reset refused or failed for at least one database. Exit code 2: the run could not start (`ERROR` line).

A catalog that `workshop_app` migrated needs one grant from that owner, run in the catalog database, or the reset ends with `ERROR`, exit 2:

```sql
GRANT SELECT, DELETE ON company TO workshop_provisioner;
```

An automated check uses `new FixtureReset(catalog).Preview()` or `.Reset()` from `Workshop.Acceptance.Harness` and passes its own temporary catalog.
