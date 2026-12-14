# Review of db/README.md (US5)

Manual review of the guide against the database contract of WSA-06. No automated test covers US5.

| # | Scenario | Check | Result |
| --- | --- | --- | --- |
| 1 | US5-AC1 | Mermaid entity relationship diagram of the catalog and company databases | pass |
| 2 | US5-AC1 | SI-1001: debit 1100 Trade Receivables 25.00, credit 4000 Product Sales 25.00 | pass |
| 3 | US5-AC1 | SI-1001: debit 5000 Cost of Goods Sold 10.00, credit 1300 Stock on Hand 10.00 | pass |
| 4 | US5-AC1 | Stock 10 to 8; due date 2026-04-04 | pass |
| 5 | US5-AC1 | Snapshot values: billing address, terms, description, unit price 12.50, unit cost 5.00 | pass |
| 6 | US5-AC1 | Opening stock: debit 1300 50.00, credit 3900 50.00 | pass |
| 7 | US5-AC1 | Starter chart table of role, code and name | pass |
| 8 | US5-AC1 | Snapshot rules | pass |
| 9 | US5-AC2 | Lease key: shared advisory lock in the company database, expression, input form, ALDER identity and key | pass |
| 10 | US5-AC3 | Writer and reader obligations, each item of contract item 6 | pass |
| 11 | US5-AC3 | Who writes schema_info and company_profile, which database holds the lease, forward-only correction | pass |
| 12 | US5-AC3 | Constraint names a writer can receive, with their rules; trigger rule names in the message | pass |
| 13 | US5-AC3 | Loading the reference data, test data only, providers of migration and reset | pass |

Reviewed on 2026-12-14 by the implementing agent. Supporting checks:

- Every constraint, unique index and trigger rule name in `db/catalog` and `db/company` (98) appears in the guide, and the guide names no other.
- The ALDER lease key expression returned `5447542366023868775` on PostgreSQL 18.
- The documented `psql` command loaded the reference data into a throw-away database; a second load failed on `uq_schema_info_single` and left on hand 10 and one journal.
