# Test Conventions

## Projects

| Kind | Project | Runner | NUnit category |
| --- | --- | --- | --- |
| Managed unit | `tests/managed/Workshop.Core.Tests` | NUnit 3 console, x86 | `Unit` |
| Managed integration (PostgreSQL) | `tests/managed/Workshop.Data.Tests` | NUnit 3 console, x86 | `Integration` |
| UI automation (FlaUI) and end-to-end | `tests/managed/Workshop.Acceptance` | NUnit 3 console, x86 | `UI`, `Acceptance`, `Smoke` |
| Native unit and integration | `tests/native/Workshop.Native.Tests` | `vstest.console.exe /Platform:x86` | traits `Unit`, `Integration` |

Run them through `build/build.ps1` switches or the `test-run` skill. Do not call runners with ad-hoc arguments in pipeline phases.

## Naming
- Unit tests: Osherove `Method_State_Expected`. One test class per production class: `<ClassName>Tests`.
- Integration and UI tests: name by behaviour, `Posting_DemandAboveStockAcrossTwoLines_IsRejected`.
- Acceptance tests: `T<nn>_<Short_Name>` classes, one per spec acceptance test.
- Mirror the production folder structure in the test project.
- Put the scenario id in the test metadata, never in the name: NUnit `[Description("US1-AC1")]`, native `TEST_METHOD_ATTRIBUTE(L"Scenario", L"US1-AC1")`, Pester `-Tag 'US1-AC1'`.

## Data
- Integration tests create their own `wsa_test_<feature>_<guid8>` database through the fixtures from WSA-05 and drop it in teardown.
- Use only the spec's fictional data. Build it with the reference-workflow fixture or builders, never with copied real-world data.
- Assert money with exact `decimal` or `Money` equality. Never compare money with a tolerance.

## UI automation
- Acquire the desktop UI lock before launching the app (`.agent/workflow/scripts/Invoke-UiLock.ps1`). Only one UI test run per machine at a time.
- Find MFC controls by resource ID and WinForms controls by `Name`.
- On failure, save a screenshot and the app logs under `TestResults/`.

## Fault injection
- Use only the named fault points from WSA-07 through `WSA_FAULTS=point:action`. Never add a test-only branch without a fault point.

## Do not test
- Test doubles, fixtures, page objects, or harness code.
