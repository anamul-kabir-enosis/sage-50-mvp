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

- MFC controls and menu commands are found by their resource ID (`res/ids_*.h`); no numeric literal appears in menu, handler or test code.
- WinForms controls are named `<form>_<field>`.
- The shell test host starts the shell through `%WINDIR%\SysWOW64\rundll32.exe out\Debug\Workshop.Shell.dll,WsShell_TestHost` (Debug only). Until the UIA spike is confirmed against the real shell (WSA-02 T054), the menu tests find items by caption.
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

ID ranges: shell 100-1999, company 2000-2999, session 3000-3499, item 5000-5999, invoice 6000-6999 (inclusive). The ID-overlap test is a contract check, not a trainee-visible behaviour.
