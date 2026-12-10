---
name: postgres-test-db
description: List, create, inspect, reset or drop the per-feature PostgreSQL 18 databases of the Workshop MVP (wsa_catalog_<key>, wsa_test_<key>_*, company DBs) with psql, never touching non-wsa databases. Use when tests fail on database state, when asked to reset or clean feature databases, or to check which databases a feature uses.
---

# Postgres Test DB

Manage the PostgreSQL databases that one feature workflow owns.

## When to use
- Integration tests fail on leftover state, or `pg_isready` fails.
- The user asks to list, reset, inspect or drop feature databases.
- Companion: `remove-worktrees` drops a feature's databases when it removes the worktree.

## Inputs
- The ticket key or FEATURE_DIR. Without it, use `$env:WSA_FEATURE_DIR`. Ask when nothing is set.
- Connection: the standard libpq variables (`PGHOST`, `PGPORT`, `PGUSER`) or `%APPDATA%\postgresql\pgpass.conf`. Never ask for or print a password.

## Steps
1. Dot-source `FEATURE_DIR/feature-env.ps1`. Read `WSA_CATALOG_DB` and `WSA_TEST_DB_PREFIX`.
2. Check the server: `pg_isready`. When it fails, report `blocked: postgres` and the service status (`Get-Service postgresql*`).
3. Check the version: `psql -d postgres -At -c "show server_version"`. It must be 18.x.
4. Run the operation from [Operations](#operations).
5. Before any drop, show the exact database names and ask the user for confirmation.
6. Report the result in the output format.

## Operations
| Operation | Command |
| --- | --- |
| List feature DBs | `psql -d postgres -At -c "select datname from pg_database where datname = '$env:WSA_CATALOG_DB' or datname like '$($env:WSA_TEST_DB_PREFIX)%' order by 1"` |
| List company DBs in the catalog | `psql -d $env:WSA_CATALOG_DB -c "<query from WSA-05's catalog schema>"`. Read the table name from `db/catalog/`. |
| Leftover test DBs (older than 1 day) | Join `pg_database` with `pg_stat_database.stats_reset`, or list by name and ask. |
| Drop one DB | `psql -d postgres -c "DROP DATABASE IF EXISTS \"<name>\" WITH (FORCE)"` |
| Reset the feature catalog | Drop `WSA_CATALOG_DB`, then run the project's provisioning: `pwsh -File tools/reset-fixtures.ps1` (WSA-07). |
| Inspect connections | `psql -d postgres -c "select datname, application_name, state from pg_stat_activity where datname like 'wsa_%'"` |

## Output format
```text
Server: PostgreSQL <version> at <host>:<port> — ready | down
Feature DBs: <name> (<size>), …
Action: <what ran> — ok | failed: <message>
```

## Done when
- The requested operation ran, or the reason it could not run is reported.

## Never
- Never drop or modify a database whose name does not start with `wsa_`.
- Never drop another feature's databases (a different key in the name).
- Never print passwords, or write them into files or commands.
