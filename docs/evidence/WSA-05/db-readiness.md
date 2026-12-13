# DB readiness (T012)

- Command: `. specs/wsa-05-postgresql-18-dev-environment/feature-env.ps1; pwsh -File tools/dev-setup.ps1 -LogPath docs/evidence/WSA-05/dev-setup-run.log`
- Result: exit 0 (roles `workshop_app` and `workshop_provisioner` created, config written). Re-run: exit 0, all components "already present" (`dev-setup-rerun.log`).
- `select version()` as `postgres`: PostgreSQL 18.7 on x86_64-windows, compiled by msvc-19.44.35230, 64-bit.
- 32-bit driver `PostgreSQL Unicode(x86)` 18.00.0009 found in the 32-bit ODBC view.
- Secret check: no value of WSA_APP_PASSWORD, WSA_PROVISIONER_PASSWORD or WSA_PG_ADMIN_PASSWORD appears in the logs or in config.json (checked programmatically, nothing printed).
- Pester US1 run: 9 passed, 0 failed (`tests/Fixtures/setup/DevSetup.Tests.ps1`).
