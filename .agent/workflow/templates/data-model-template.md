# Data Model: [FEATURE NAME]

**Ticket**: [WSA-nn] | **Migrations**: `db/[catalog|company]/[NNNN]_[name].sql`

<!--
Money: numeric(19,4) in PostgreSQL, decimal/Money in managed code, the shared fixed-point type in native code. Never float/double.
Quantities: numeric(19,4) unless the spec says integer units.
Dates: date for business dates; timestamptz only for audit columns.
Every migration is idempotent and ordered (rubric DB1).
-->

## [Entity name]

**Database**: [catalog | company] | **Table**: `[schema.table]`
**Read by**: [native ADO adapter / Npgsql repository / both] | **Written by**: [layer + transaction owner]

| Column | PG type | Null | Default | Rule (FR / MVP id) |
| --- | --- | --- | --- | --- |
| `[id]` | `[bigint generated always as identity]` | no | | |
| `[code]` | `[varchar(20)]` | no | | unique per company ([MD-0x]) |
| `[amount]` | `numeric(19,4)` | no | `0` | ≥ 0 ([FR-00x]) |
| `[doc_date]` | `date` | no | | |

**Constraints**: [PK, FK, unique, check constraints]
**Indexes**: [index — the query it serves]

**State transitions** *(if the entity has a lifecycle)*:
```text
[Draft] --post--> [Posted] --void--> [Voided]
```
- [Transition]: [guard], [side effects, e.g. stock movement], [who performs it]

**Validation rules**: [from requirements, with FR ids]

## Relationships

- [Entity A] 1—* [Entity B]: [meaning, delete behaviour]

## Fixture data

<!-- Only the MVP spec's fictional reference data (ALDER, C100, V200, P300, SI-1001…). Built through the WSA-05/07 builders. -->
| Entity | Records |
| --- | --- |
| [Item] | [P300, on hand 10, price 12.50] |
