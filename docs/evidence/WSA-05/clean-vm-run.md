# WSA-05 clean-VM run and 32-bit ODBC screenshot (T077; FR-001, FR-019, SC-001)

**Status: Deferred by the operator on 2026-12-13, owner: operator.** No clean-VM run was made. Nothing below is a result. The 32-bit `odbcad32` screenshot is taken by the operator separately from the clean-VM run (see its own table below).

## Before the run

`tools/dev-setup.ps1` checks for PostgreSQL 18 and the 32-bit psqlODBC driver; it does not install them. SC-001 starts from a machine that has both, installed as `docs/dependencies.md` describes (steps 2 and 3). Setup creates the `wsa_proof` database that the integration run reads, by running `db/proof/Initialize-ProofDb.ps1`.

## Checklist

| Step | Action | Expected | Status | Result |
| --- | --- | --- | --- | --- |
| 1 | Take a Windows VM with no PostgreSQL and no psqlODBC. Install the build prerequisites of `docs/build.md`, PowerShell 7.2+ and Pester 5 or later. Clone the repository. | Tools present | pending operator | |
| 2 | Install PostgreSQL 18 (`docs/dependencies.md`), service running on `localhost:5432`. | Service running | pending operator | |
| 3 | Install the 32-bit (x86) psqlODBC Unicode driver at the version in `docs/dependencies.md`. | Driver installed | pending operator | |
| 4 | Copy `.env.example` to `.env` and set the three passwords. | `.env` is ignored by git | pending operator | |
| 5 | `pwsh -File tools/dev-setup.ps1 -LogPath <log>` | Exit 0; roles, `wsa_proof` and config `created` | pending operator | |
| 6 | Run step 5 again. | Exit 0; roles, `wsa_proof` and config `already present` | pending operator | |
| 7 | Set `WSA_APP_PASSWORD`, `WSA_PROVISIONER_PASSWORD` and `WSA_PG_ADMIN_PASSWORD` as process environment variables (the tests do not read `.env`), then `pwsh -File build/build.ps1 -Configuration Debug -Test -Integration` | Exit 0 | pending operator | |
| 8 | `pwsh -File db/proof/Invoke-SelfTest.ps1 -OutputPath <log>` | `MATCH` | pending operator | |

## 32-bit ODBC administrator screenshot

Taken by the operator on the operator's machine, separately from the clean-VM run.

| Step | Action | Status |
| --- | --- | --- |
| 1 | Start `C:\Windows\SysWOW64\odbcad32.exe` (the 32-bit administrator, not the System32 one). | pending operator |
| 2 | Open the **Drivers** tab and scroll to `PostgreSQL Unicode(x86)` so that its name and version are visible. | pending operator |
| 3 | Capture only that window. Check that the image shows no user name, machine name or local path. | pending operator |
| 4 | Save it as `docs/evidence/WSA-05/odbcad32-x86-drivers.png` and link it in `docs/traceability/WSA-05.md`. | pending operator |

## Record when run

Date, operator role, machine description (Windows edition and version only), dev-setup exit codes, test totals.
