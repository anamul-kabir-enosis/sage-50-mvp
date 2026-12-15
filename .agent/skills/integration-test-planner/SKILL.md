---
name: integration-test-planner
description: Derive the minimal set of Workshop integration tests — real PostgreSQL through Npgsql or COM ADO/psqlODBC, COM registration, bridge wiring, fault points — covering only behaviour unit tests cannot prove, never duplicating unit tests. Use when asked which integration tests code needs, to plan DB or posting tests, or to check integration coverage for a task.
---

# Integration Test Planner

Plan integration tests only for behaviour that depends on a real external system or real wiring. The same behaviour is never tested at both levels.

## When to use
- "What integration tests does X need?", "plan DB tests for posting", "is the migration covered?".
- Companions: `unit-test-planner` takes pure-logic rows. `wsa-feature-acceptance-test-design` maps UI scenarios to FlaUI tests.

## Inputs
- The target: class, function, migration or task. Ask when missing.
- Whether to write the tests after the plan (default: plan only).

## Steps
1. **Quick exit.** When the target has no external boundary (no DB, ODBC, COM, file, registry, or wiring), reply "unit-only" and hand off to `unit-test-planner`.
2. Read `.agent/rules/test-conventions.md`, `sql-npgsql-conventions.md` and `com-ado-conventions.md`.
3. Pick the project: managed DB tests in `tests/managed/Workshop.Data.Tests` (category `Integration`); native DB tests in `tests/native/Workshop.Native.Tests` (trait `Integration`).
4. Find the existing integration tests and unit tests for the target in those projects only.
   Find the target's entry points, callers and external systems with the `src/` graph: `graphify query` / `path --graph <graph>` (`.agent/rules/graphify.md`). Narrow the query or raise `--budget` when the output is cut. Without a graph, grep.
5. List the boundary behaviours with [Boundary rows](#boundary-rows). Write each one as `<behaviour> — needs <real system> because <what a fake cannot prove>`.
6. Gate each row: when a unit test with fakes could prove the same assertion, hand it to the unit plan and drop it here.
7. De-duplicate: drop rows whose assertion a unit test already makes. Narrow rows with partial overlap.
8. Plan [Data and isolation](#data-and-isolation) for each kept row.
9. Report the plan in the output format. When the user asks, write the tests and run them with `test-run`, tag `integration-db`.

## Boundary rows
| Category | Examples |
| --- | --- |
| Persistence (Npgsql) | Query returns the right rows, constraints reject bad data, transaction commit and rollback, migrations apply in order and are idempotent |
| Persistence (COM ADO/psqlODBC) | Native recordset mapping, parameter types, decimal and date round-trip through the 32-bit driver |
| Posting | Stock and balances change atomically; a failure at a fault point leaves no partial write |
| Session | Catalog vs company DB connection switching; two companies never share a connection |
| COM / wiring | The session-status COM class activates, and the bridge loads the managed assembly |
| Provisioning | A new company DB is created, migrated and registered in the catalog |

## Data and isolation
- Each test fixture creates its own database named `$env:WSA_TEST_DB_PREFIX` + an 8-character guid, through the WSA-05 fixtures, and drops it in teardown.
- Seed only the MVP spec's fictional data through the reference-workflow builders.
- Inject failures with the named fault points only: `$env:WSA_FAULTS = 'posting.before_commit:throw'`. The fault points are: `provision.after_create_db`, `provision.before_ready`, `posting.after_stock_write`, `posting.before_commit`, `item.before_commit`, `open.after_native_connect`, `open.after_managed_connect`, `close.during_critical_write`.
- After a fault, assert what did **not** change.

## Output format
Above the table: test project, file, fixture used, and the reason integration is needed.

| Test | Boundary (category + behaviour) | Real system | Fault point | Unit hand-off |
| --- | --- | --- | --- | --- |

Below the table:
- Rows handed to the unit plan.
- Flags: missing fixture, missing fault point (needs a `contract-change` issue to WSA-07).
- Counts: existing N / new N / handed to unit N / dropped N.

## Done when
- Every kept row names the real system and why a fake cannot prove it.
- No kept row duplicates a unit test assertion.

## Never
- Never connect to a database without the `wsa_test_` prefix, or share one database across fixtures.
- Never add a new fault point or test hook outside WSA-07's owned paths.
- Never assert money with a tolerance.
