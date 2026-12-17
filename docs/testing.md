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

An ignored entry never changes a test, but it is not silent on the managed side: for each ignored entry, once for each distinct entry of a setting, `FaultPoints` writes one warning, `fault entry '<entry>' ignored: <reason>`, to the sink in `FaultPoints.Log` (or to `Trace`). The reason is `malformed` (no `:`), `unknown point '<point>'`, `unknown mode '<mode>'`, `mode '<mode>' is not allowed at <point>` or `invalid value '<action>' for mode '<mode>'`; the last three list the modes the point allows. The line is written when a point is reached, or when `ActiveMode` or `StateCheckTimesOut` read the setting, and again after the setting or the sink changes. Blank entries and the four startup points are not reported. The native side does not log ignored entries; check a setting that a native point ignores against the table above.

Points: `provision.after_create_db`, `provision.before_ready`, `posting.after_stock_write`, `posting.before_commit`, `item.before_commit`, `open.after_native_connect`, `open.after_managed_connect`, `close.during_critical_write`, `diag.selftest`, `provision.migrate`, `provision.validate`, `provision.reserve_barrier`, `provision.catalog_refusal` (13, the same list in the native header and in `Workshop.Contracts.Testing.FaultPoints.Names`). Only `diag.selftest` has a call site in this repository; the four `provision.*` points added for contract-change #56 are reached by WSA-08 code (see "Provisioning fault modes"). The startup points `launcher.unhandled_error:throw`, `launcher.log_folder_unavailable:fail`, `shell.start_failure:fail` and `view.hello_open_failure:throw` use the same variable and keep their own actions.

A point that has a setting logs `fault <point> side=<native|managed> action=<action> reached`, then `... left` after a delay or a block, and `... code=9001` when it reports the code. Native lines go to the application log. Managed lines go to the sink in `Workshop.Contracts.Testing.FaultPoints.Log`, or to `Trace` when no sink is set.

The self-test (`--diagnostics-selftest`, or Diagnostics > Self-test) reaches `diag.selftest` on both sides and exits with code 12 when either reports 9001. From the menu this ends the application without a message. A delay or block that outlasts the 4000 ms self-test watchdog also ends it with code 12, without a 9001 line.

### Provisioning fault modes

Contract-change #56 (requested by WSA-08) adds modes that exist on the managed side only. They use the grammar `mode[:key[=value]]...`: colon-separated segments, no comma and no semicolon inside, so one `WSA_FAULTS` entry is still `point:action`. `fail`, `delay:<ms>` and `block:<event>` stay valid at every point.

| Point | Modes | Meaning |
| --- | --- | --- |
| `provision.after_create_db` | `hold` | holds a second session open on the new database; the step goes on |
| | `fail_and_hold` | holds the session, then reports 9001 (one mode) |
| | `drop_connection` | drops the attempt's connection |
| | `alter_creator` | changes the creator record to another operation id |
| | `timeout`, `hang` | the step times out, and so does the database state check |
| `provision.migrate` | `hold`, `drop_connection`, `timeout`, `hang` | as above, at the migrate step |
| `provision.validate` | `hold`, `drop_connection`, `timeout`, `hang` | as above, at the validate step |
| | `schema_version`, `missing_mapping`, `identity_mismatch` | validation reports schema version 1 instead of 2, a missing "Accounts Receivable 1100" mapping, or a company identity that differs from the catalog; the point returns normally and the consumer reads the mode |
| `provision.reserve_barrier` | `barrier:<parties>` | releases `<parties>` callers (2 to 16) together |
| `provision.catalog_refusal` | `refuse:target=<ready\|failed\|all>:phase=<before_create\|after_create>` | selects a catalog trigger; the point has no call site |
| `provision.before_ready` | none new | `fail`, `delay`, `block` |

Allow-list rule: each point accepts only the modes in its rows. A mode that the point does not allow, an unknown key, a bad value, a party count outside 2 to 16 or a non-numeric one makes the entry invalid, and an invalid entry is ignored like any malformed entry; the last valid entry still wins. The native header knows the four names and its three actions; a managed-only mode at a new point (for example `provision.migrate:hold`) is ignored natively as any unknown action is.

Two discrepancies between issue #56 and the WSA-08 spec are settled by taking the union. `provision.validate` accepts the four step modes and the three consumer modes, so either reading works; WSA-08 confirms which it uses and unused tokens are harmless. Both `hold` and `fail_and_hold` exist, because WSA-08 pairs a plain `hold` with a failing migrate or validate point.

Reading the setting from test code:

- `FaultPoints.Reach(point, FaultContext)` applies the mode. `Reach(point)` is the same call with no context.
- `FaultPoints.ActiveMode(point)` returns the mode token of the last valid entry, or null. The consumer reads `schema_version`, `missing_mapping` and `identity_mismatch` with it; `Reach` does nothing for them.
- `FaultPoints.StateCheckTimesOut(point)` is true while `timeout` or `hang` is active at the point, so the consumer's database state check can time out as well.

`IFaultEffects` and `FaultContext`: `Workshop.Contracts` has no database code, so the modes `hold`, `fail_and_hold`, `drop_connection` and `alter_creator` call a test-supplied `IFaultEffects` (`Hold`, `DropConnection`, `AlterCreator`, `Reset`) registered in `FaultPoints.Effects`. `FaultContext` carries the database name, the operation id and a cancellation token. A WSA-08 fixture implements the seam with Npgsql: `hold` opens a second connection to `DatabaseName` and keeps it, `drop_connection` terminates the attempt's backend, `alter_creator` updates the creator record to another operation id. With no seam registered, such a mode logs a warning and fails with 9001, so a missing consumer is never a silent pass.

`timeout` and `hang`: `timeout` throws `FaultTimeoutException` (a `TimeoutException`) at once. `hang` waits on the context's cancellation token, then throws the same exception; with no token it waits 30 000 ms like `block` and reports 9001. For both, `StateCheckTimesOut` is true.

`barrier:<parties>`: one in-process `System.Threading.Barrier` per point name, so the callers must be tasks of one test process. The first caller waits for the others; a caller that is not joined within 30 000 ms reports 9001. `FaultPoints.ResetBarriers()` disposes the barriers. A barrier across processes is not supported.

`CatalogRefusal`: `CatalogRefusal.Parse("refuse:target=..:phase=..")` returns null for an invalid pair (`before_create` takes `all` only) or else an object with `InstallSql` and `RemoveSql`, fixed SQL literals selected by the two enums and never built from input. `InstallSql` creates the function `wsa_test_catalog_refusal` and the trigger `tr_company_wsa_test_refusal` on `company` of a test catalog and can be run again; `RemoveSql` drops both. A fixture runs them on a catalog database it owns (psql in the harness, Npgsql in WSA-08 tests). Never run them on a shared or real catalog. Guard rule: `InstallSql` starts with a check that raises an error and stops the script, so nothing is installed, unless `current_database()` starts with `wsa_test_` (the prefix of the harness `TempCatalog` and of the WSA-08 `PgTestDatabase` catalogs, for example `wsa_test_wsa07_cat_...`). A catalog named `wsa_catalog_...`, `postgres` or `wsa_c_...` is refused with `wsa_test_catalog_refusal install refused: database <name> is not a test database`. A refused write raises an exception whose message names `tr_company_wsa_test_refusal` (it does not use `wsa_reject`) and ends with the removal statements below. The writes refused, by their names in WSA-08 `CatalogSql`:

| phase | target | Refused writes |
| --- | --- | --- |
| `before_create` | `all` | `ReserveInsert`, `ReserveTakeover` |
| `after_create` | `ready` | `MarkReady` |
| `after_create` | `failed` | `MarkFailedKeepPointer`, `MarkFailedClearPointer`, `ClearPointer` |
| `after_create` | `all` | `MarkReady` and the three failed writes; not `MarkProvisioning`, so the row stays in the provisioning state |

`FaultRepeat.Run(reset, body, count = FaultRepeat.FixedCount)` runs a scenario `FixedCount` (20) times. Before each repeat it calls `FaultPoints.ResetBarriers()`, then `IFaultEffects.Reset()` (which releases held sessions), then the caller's `reset(repeat)` (the database fixture reset; WSA-08 passes its own), and only then `body(repeat)`. A failing repeat is logged as `repeat i of n` and the original exception is rethrown unchanged.

Removing the trigger by hand: `RemoveSql` is exactly these statements. Run them with psql on the catalog database that a failed fixture left behind (no guard is needed, and they are safe to run again):

```sql
DROP TRIGGER IF EXISTS tr_company_wsa_test_refusal ON company;
DROP FUNCTION IF EXISTS wsa_test_catalog_refusal();
```

Who uses what (WSA-08 follow-up, not edited by WSA-07): `ProvisionFaultPointsAdapter` should call `FaultPoints.Reach(name, context)` instead of the WSA-03 startup parser, and register an Npgsql `IFaultEffects` in its integration tests. `ReserveRaceIntegrationTests` call `Reach("provision.reserve_barrier")` with `WSA_FAULTS=provision.reserve_barrier:barrier:2` inside `FaultRepeat.Run`. Its US2 rows read `hold`, `fail_and_hold`, `drop_connection`, `alter_creator`, `timeout`, `hang` at `after_create_db`, `migrate` and `validate`, `ActiveMode` for the three validate modes, and `CatalogRefusal` for the catalog refusal rows. Its Release scan adds the new names.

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
