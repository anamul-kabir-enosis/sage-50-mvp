# Quickstart / Validation: [FEATURE NAME]

**Ticket**: [WSA-nn]

<!-- Runnable validation only. No implementation code. Link to contracts/ and data-model.md instead of repeating them. -->

## Prerequisites

- Developer machine prepared with `tools/dev-setup.ps1` (Visual Studio v142 toolset with MFC and C++/CLI, PostgreSQL 18, 32-bit psqlODBC).
- Feature worktree: `.worktrees/wsa-[nn]-[short-name]`.
- Feature environment: `. specs/wsa-[nn]-[short-name]/feature-env.ps1`. It sets `WSA_CATALOG_DB` and `WSA_TEST_DB_PREFIX`.

## Setup

```powershell
. <FEATURE_DIR>/feature-env.ps1
pwsh -File build/build.ps1 -Configuration Debug
[fixture or migration command, e.g. pwsh -File tools/reset-fixtures.ps1]
```

## Run / Test commands

```powershell
[scoped commands from plan.md → Verification]
```

## Validation scenarios

<!-- Reference spec scenario ids. Do not restate the Gherkin. -->
| Scenario | How to observe | Expected |
| --- | --- | --- |
| US1-AC1 | [Run the app, open ALDER, …] or [test name] | [invoice total 25.00] |
| US1-AC2 | […] | […] |

## Expected outcomes

- [Observable end state, e.g. on-hand for P300 is 8 after the reference workflow]
- [Evidence produced under `docs/evidence/WSA-nn/`]
