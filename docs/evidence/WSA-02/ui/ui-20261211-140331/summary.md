# UI automation summary: WSA-02 (ui-20261211-140331)

Filter: `TestCategory=UI&FullyQualifiedName~Shell` under Invoke-UiLock.ps1 -Owner WSA-02, Debug then Release (build + run). Lookup is by caption (AutomationId unconfirmed on this ARM64 machine).

| Scenario | Test | Debug | Release | Screenshot |
| --- | --- | --- | --- | --- |
| US5-AC1 | ShellMenu_TopLevelMenusOpened_ListEveryMvpCommand | Passed (3 s) | Passed (2 s) | none (harness writes none) |
| US5-AC2 | ShellMenu_SessionNotReady_DisablesEveryCommandExceptExit | Passed (3 s) | Passed (3 s) | none (harness writes none) |

Evidence: [Debug/run.log](Debug/run.log), [Release/run.log](Release/run.log) (full build and vstest console output, exit code 0 both).

## Notes
- Screenshots: the Workshop.Acceptance harness (ShellTestHost, ShellMenuTests) contains no screenshot code, so none were produced. None were fabricated.
- TRX: build.ps1 wrote no TRX file for this run; the run logs are the record.
- Fixtures: tools/reset-fixtures.ps1 does not exist and no catalog database applies to this ticket; the reset step was skipped.
- Workshop.Core.Tests, Workshop.Data.Tests and Workshop.Native.Tests matched zero tests for the UI filter, as expected.
