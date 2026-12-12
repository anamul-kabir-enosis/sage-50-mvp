# ADR-0004: Password handling for the database side

## Status

Accepted (operator decision, WSA-05 plan)

## Context

WSA-05 (FR-003, US6) needs three secrets: the application role, the provisioning role and a PostgreSQL superuser for role creation. None may reach the repository, logs, evidence or config.

## Decision

Passwords come from the environment only: `WSA_APP_PASSWORD`, `WSA_PROVISIONER_PASSWORD` and `WSA_PG_ADMIN_PASSWORD` (role `postgres`, override `WSA_PG_ADMIN_ROLE`). A git-ignored `.env` may supply them. `.env.example` lists names only. `config.json` holds host, port, role names and the catalog name, never a password.

Redaction differs by layer. The PowerShell scripts remove only the supplied password literals from their output and logs; they do not search for `Pwd=` or `Password=` values. The managed error mapping removes `Pwd=`/`Password=` values and the supplied password; the native one removes `Pwd=` values and the supplied password.

## Future option

Windows user-protected storage (DPAPI, `ProtectedData` with the current-user scope) could hold the role passwords for the running app instead of environment variables. It is not implemented in the MVP.

## Consequences

- Setup stops with a message naming the missing variable before any role is created (exit code 10).
- Error messages on both data paths are redacted.
- The error kinds are amended by `Other`, the catch-all for failures outside the three defined kinds (plan D2); `DriverMissing` is native only.
- Process hop: WSA-03 (#4) is merged. It delivered the bridge and a Debug `--diagnostics-selftest` round trip, but not the database proof path (`--diagnostics-selftest --db`, contract change CC-4, recorded and not opened as an issue). The test-time `NativeProofRowProcessReader` and the `NativeProofExport` hop therefore remain. They are to be deleted, and the bridge called instead, when that path exists.

## Ticket

WSA-05 (issue #6).
