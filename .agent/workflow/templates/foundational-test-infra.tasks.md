## Phase 2: Test infrastructure (conditional)

> **Skip this entire phase** when `test-profile.md` has `status: ready`.
> Written to `FEATURE_DIR/test-infra-proposal.md` when the human accepts `design.test_infra_proposal`. sdd-tasks copies it into tasks.md before the user-story phases.
> Placeholders: `{Area}` feature folder mirroring production (e.g. `Items`), `{ticket_key}`, `{first_scenario}`, `{first_test}`.

- [ ] T020 [P] [test-impact:build-only] Create the `{Area}/` test folders mirroring production, and add them to the test projects — `tests/managed/Workshop.Core.Tests/{Area}/`, `tests/managed/Workshop.Data.Tests/{Area}/`, `tests/native/Workshop.Native.Tests/{Area}/`
- [ ] T021 [P] [test-impact:build-only] Wire NUnit categories (`Unit`, `Integration`, `UI`) and native traits (`Unit`, `Integration`) for the new test classes, so `build/build.ps1 -Filter` selects them
- [ ] T022 [test-impact:integration-db] Add a fixture/builder for the ticket's reference data (MVP fictional records only) on top of the WSA-05 database fixture. It creates `$env:WSA_TEST_DB_PREFIX<guid8>` and drops it in teardown — `tests/managed/Workshop.Data.Tests/{Area}/{Area}Fixture.cs`
- [ ] T023 [test-impact:ui-automation] *(only when ui_surface)* Add the page object for the new window on the WSA-07 harness, and document control IDs / WinForms `Name`s in the contracts — `tests/managed/Workshop.Acceptance/{Area}/{Area}Page.cs`, `FEATURE_DIR/contracts/resource-ids.md`
- [ ] T024 [test-impact:unit-native] Add the first failing test `{first_test}` for `{first_scenario}` (RED: it fails on the assertion, not on a build error) — `[test file]`
- [ ] T025 [test-impact:none] Update `test-profile.md`: test folders, filters, feature filter command, status → `ready`
- [ ] T026 [test-impact:integration-db] Verify the harness: run the feature filter from test-profile.md and expect exactly `{first_test}` to FAIL
