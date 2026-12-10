# SQL, Migrations, and Npgsql Conventions

Applies to `db/**`, `src/managed/Workshop.Data/**`, and every SQL statement in native code.

## Migrations
- Shared plain SQL files: `db/catalog/V<nnn>__<name>.sql` and `db/company/V<nnn>__<name>.sql`.
- Never edit a merged migration. Add a new `V<nnn>` file. The runner rejects changed checksums.
- A schema change outside WSA-06 needs a `contract-change` issue first.
- Bump `SupportedSchemaVersion` in C# and `SchemaVersion.h` together. A test keeps them equal.

## Database naming
- Company DB names come from `wsa_c_<company_id without dashes>`. Never derive a DB name from user input.
- Test DBs: `wsa_test_<feature>_<guid8>`. Cleanup drops only `wsa_test_*` and `wsa_c_*` databases.
- Each feature run uses its own catalog: `WSA_CATALOG_DB=wsa_catalog_<feature key>` (see [parallel-features.md](../workflow/parallel-features.md)).

## Npgsql
- Every value is an `NpgsqlParameter`. Never concatenate values into `CommandText`.
- Dispose commands, readers, and connections with `using`.
- Map `PostgresException.SqlState`: `23505` → duplicate (with the constraint name), `23503` → reference, `40001`/`40P01` → conflict.
- Money: `numeric(12,2)` ↔ `decimal`. Dates: `date` ↔ `DateTime` with `Kind=Unspecified`.

## Queries
- Every list query has an explicit, stable `ORDER BY` that ends with the immutable key.
- Optional filters use `(@p IS NULL OR column = @p)` with typed parameters, or build the predicate list from a fixed set of fragments. Never splice user text.
