# Test profile

status: [ready | partial | missing]
ticket: [WSA-nn]
profile: [profile]
layers: [layers]
primary_verification: [tags]
ui_surface: [true | false]

<!-- Written by wsa-feature-test-infra-detect. Commands come from .agent/workflow/verify-matrix.md. -->

## Test projects

| Project | Kind | Runner | Category / trait | Feature folder | Exists |
| --- | --- | --- | --- | --- | --- |
| `tests/managed/Workshop.Core.Tests` | managed unit | NUnit 3 console, x86 | `Unit` | `[Area]/` | [yes/no] |
| `tests/managed/Workshop.Data.Tests` | managed integration (PG) | NUnit 3 console, x86 | `Integration` | `[Area]/` | |
| `tests/native/Workshop.Native.Tests` | native unit/integration | vstest.console /Platform:x86 | traits `Unit`, `Integration` | `[Area]/` | |
| `tests/managed/Workshop.Acceptance` | FlaUI UI + E2E | NUnit 3 console, x86 | `UI`, `Acceptance`, `Smoke` | `[Area]/` | |

## Environment

Run from the worktree root `{worktree}` after:

```powershell
. {feature_dir}/feature-env.ps1
```

| Variable | Value |
| --- | --- |
| `WSA_CATALOG_DB` | `{catalog_db}` |
| `WSA_TEST_DB_PREFIX` | `{test_db_prefix}` |

## Commands

### build-only
```powershell
pwsh -File build/build.ps1 -Configuration Debug
```

### unit-managed
```powershell
pwsh -File build/build.ps1 -Configuration Debug -Test -Filter "TestCategory=Unit&FullyQualifiedName~{Class}"
```

### unit-native
```powershell
pwsh -File build/build.ps1 -Configuration Debug -Test -Filter "{TestClass}"
```

### integration-db
```powershell
pwsh -File build/build.ps1 -Configuration Debug -Test -Integration -Filter "TestCategory=Integration&FullyQualifiedName~{Area}"
```

### ui-automation (under the desktop UI lock)
```powershell
pwsh -File .agent/workflow/scripts/Invoke-UiLock.ps1 -Owner {ticket_key} -Command { pwsh -File build/build.ps1 -Configuration Debug -Test -Integration -Filter "TestCategory=UI&FullyQualifiedName~{Area}" }
```

### acceptance-full (under the desktop UI lock; Debug and Release)
```powershell
pwsh -File .agent/workflow/scripts/Invoke-UiLock.ps1 -Owner {ticket_key} -Command 'pwsh -File tools/run-acceptance.ps1 -Configuration Debug -Candidate (git rev-parse HEAD)'
```

### Feature filter (final verify of a wave)
```powershell
[the single filtered command that covers every test this ticket adds]
```

## Prerequisites from other tickets

| Needed | Owner | Status |
| --- | --- | --- |
| `build/build.ps1` with `-Test -Integration -Filter` | WSA-02 | [present / missing] |
| PG test-database fixtures (`WSA_TEST_DB_PREFIX`) | WSA-05 | |
| FlaUI harness, page objects, fault points | WSA-07 | |

## Gaps

- [missing test project folder / fixture / page object / build switch]

## Detection notes

- [what was found where, e.g. "Workshop.Data.Tests exists, no Items/ folder"]
