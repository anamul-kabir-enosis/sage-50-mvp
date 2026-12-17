# Database guide: schema version 3

One **catalog** database lists the companies. Each company has its **own** database; no table holds two companies.

| Folder | Content |
| --- | --- |
| `catalog/` | migrations of the catalog database (version 2: structure, then the reader view) |
| `company/` | migrations of a company database (version 3: structure, starter chart, then creator record) |
| `fixtures/` | reference data for tests; never shipped |
| `proof/` | the dual data-path proof of WSA-05; not part of this schema |

## Migrations

`Workshop.Data.Migrations.MigrationRunner` applies `MigrationSet.Catalog` or `MigrationSet.Company` to an open connection, one transaction per version, and records each version and its checksum in `schema_migrations`. Only the runner changes database structure; native code never does.

- A new version is a new `Vnnn__name.sql` file and one entry in `src/managed/Workshop.Data/Migrations/MigrationScripts.resx`. A company script ends by setting `schema_info.version` to its own number.
- **A wrong applied migration is corrected only by a new version.** The runner refuses a changed, unknown or missing version, and a database that holds objects but no history.
- A database error in the runner's first history check (for example missing rights) and client-side errors such as a command timeout, including while waiting for the runner lock, surface as Npgsql exceptions, not `MigrationException`; the caller handles both.
- The supported company version is `MigrationRunner.SupportedSchemaVersion` and `wsa::kSupportedSchemaVersion` (`src/native/Workshop.Common/SchemaVersion.h`); they change together.

## Entity relationships

```mermaid
erDiagram
    vendor |o--o{ item : "is primary vendor of"
    item ||--o| inventory_balance : "has stock"
    item ||--o{ stock_movement : "moves"
    item ||--o{ sales_invoice_line : "is sold on"
    customer ||--o{ sales_invoice : "receives"
    sales_invoice ||--o{ sales_invoice_line : "has"
    journal_entry ||--o{ journal_line : "has"
    account ||--o{ journal_line : "is posted to"
    account ||--o{ account_mapping : "serves a role"
    sales_invoice ||..o{ stock_movement : "source, no foreign key"
    sales_invoice ||..o| journal_entry : "source, no foreign key"
    schema_info {
        integer version
        uuid company_id
    }
    company_profile {
        uuid company_id
        varchar code
        date first_posting_date
    }
    company {
        uuid company_id PK
        varchar code UK
        text database_name UK
        text status
    }
    company_creator_record {
        uuid company_id
        uuid operation_id
        text database_name
    }
```

`company` is in the catalog database; all other entities are in a company database. Both kinds hold `schema_migrations`. An opening stock movement and its journal refer to the item through `source_type` `OPENING_STOCK` and the item key.

## Starter chart

The five accounts are system accounts. Code and name are found through `account_mapping`; writers look an account up by role.

| Role | Code | Name | Type | Normal side |
| --- | --- | --- | --- | --- |
| AR | 1100 | Trade Receivables | asset | debit |
| INVENTORY | 1300 | Stock on Hand | asset | debit |
| OPENING_BALANCE | 3900 | Opening Balance Equity | equity | credit |
| SALES | 4000 | Product Sales | income | credit |
| COGS | 5000 | Cost of Goods Sold | expense | debit |

## Posting rules

Every journal has lines, each line has exactly one positive side (debit or credit), and the debits of a journal equal its credits. The database checks this at commit.

**Opening stock** of the reference data, P300, 10 at 5.00, dated 2026-01-01:

| Account | Debit | Credit |
| --- | --- | --- |
| 1300 Stock on Hand | 50.00 | |
| 3900 Opening Balance Equity | | 50.00 |

**Invoice SI-1001**: C100 buys 2 of P300 on 2026-03-05, terms 30 days, due 2026-04-04.

| Account | Debit | Credit |
| --- | --- | --- |
| 1100 Trade Receivables | 25.00 | |
| 4000 Product Sales | | 25.00 |
| 5000 Cost of Goods Sold | 10.00 | |
| 1300 Stock on Hand | | 10.00 |

P300 on hand goes from 10 to 8, with a `SALE` stock movement of -2 at 5.00.

## Snapshot rules

A posted invoice keeps the values it was posted with. A later change of the customer or item does not change it.

| Record | Snapshot | SI-1001 |
| --- | --- | --- |
| `sales_invoice` | `billing_address_snapshot`, `terms_days_snapshot` | 18 Meadow Way, 30 |
| `sales_invoice_line` | `description_snapshot`, `unit_price_snapshot`, `unit_cost_snapshot`, `line_total` | Poster Board, 12.50, 5.00, 25.00 |

Readers show the snapshots, never the current master values.

## Company access lease key

The lease is not a stored record. It is a **shared advisory lock held in the company database**, keyed by the company identity. Both stacks compute the key in the database, so they get the same value:

```sql
SELECT ('x' || substr(md5(($1::uuid)::text), 1, 16))::bit(64)::bigint;
```

The input is the company identity as 36 lowercase characters with hyphens. ALDER, `c3f6c619-76c0-4ce8-ab6c-80052b2fdd22`, gives `5447542366023868775`. Take it with `pg_advisory_lock_shared(key)`.

## Writer and reader obligations

**Values**

- `selling_price` and `standard_cost` have no declared scale: the database rejects more than two decimals instead of rounding. Native readers select them as `::numeric(12,2)`.
- Calculated amounts (`numeric(12,2)`), quantities and terms (`integer`) are rounded by the database, so writers supply exact values.
- Writers supply `reference_norm` (trim, then ASCII uppercase) and the line and invoice totals. **The database checks neither**: it does not compare `reference_norm` with `reference`, so a wrong normalized reference can store one reference twice for one customer.
- The editor and posting check the posting date against the first posting date, the due date, and that an invoice has at least one line.
- Writers compare `row_version` with the value they read and never set it; the database advances it on every update. It advances the version on update only: an insert stores whatever it is given, so writers omit the column and take the default 1.
- Codes (account, customer, vendor, item) are 1 to 20 of `A-Z`, `0-9`, `-`. A company code is 3 to 16 of `A-Z`, `0-9`, starting with a letter. A saved code never changes.

**Posting**

- `source_id` is the lowercase hyphenated invoice key for `SALES_INVOICE` and the item key (a positive number) for `OPENING_STOCK`.
- One journal per `(source_type, source_id)`; one source may have several stock movements.
- Writers of journal rows use the **read committed** isolation level. The balance check locks the journal row, which prevents write skew only there: under repeatable read a second writer does not see the first one's lines.
- A writer other than the table owner needs, besides its table rights, `UPDATE` on `journal_entry`, because the balance check locks that row.
- Posted invoices, invoice lines, stock movements, journals and account mappings cannot be deleted. The database does not stop an update of a posted row that keeps the rules above, so writers never update one.

**Companies and provisioning**

- Provisioning writes `schema_info` (version: the highest applied migration) and `company_profile` in one transaction; later migrations keep `version` current. `company_id` cannot be changed afterwards, in the company database or in the catalog, and a retry keeps it.
- `first_posting_date` and `database_name` are required when a company is reserved.
- A company code stays unique in every status; a retry reuses the failed or reserved record.
- Status `provisioning` for a `provisioning_operation_id` records that this operation created the database, so the provisioner sets it only after its own `CREATE DATABASE` succeeded. A failed create (for example, the name exists) drops nothing and ends `failed`, leaving the code free for retry. After a crash between the create and `provisioning`, every retry fails on the existing name (the kept `company_id` fixes `wsa_c_<id>`) until an operator drops that database.
- **Creator pointer.** The catalog keeps the creator operation of a company in `provisioning_operation_id`; there is no second column. It is unique, set at reserve, kept on every failure and cleared when the company is ready.
- **Creator record.** `company_creator_record` (`company_id`, `operation_id`, `database_name`) holds one row per company database: the operation that created it. Removal of a failed database compares this row with the operation and the catalog row. Provisioning writes it right after `CREATE DATABASE`, before the first migration, so the writer creates the table itself with the same statements as migration version 3 (`CREATE ... IF NOT EXISTS`); the migration runner ignores this table when it checks for stray objects, and a test keeps the two definitions equal. `workshop_provisioner` is granted `SELECT` and `INSERT` on it, and no `UPDATE` or `DELETE`; the grant is made by the migration, and only when the role exists.
- **Reader view.** `company_catalog_reader` (catalog version 2) is the read-only view for session open: `company_id`, `code`, `display_name`, `first_posting_date`, `status`, `database_name`, `schema_version` of every company, without the creator pointer. `workshop_app` and `workshop_provisioner` get `SELECT` on it, when they exist. The view reads `company` with its owner's rights, so a reader needs no right on `company`.
- **Blank set.** `wsa_is_blank` is the same function in both databases and covers the set of .NET `char.IsWhiteSpace` (U+0009 to U+000D, U+0020, U+0085, U+00A0, U+1680, U+2000 to U+200A, U+2028, U+2029, U+202F, U+205F, U+3000). The company name check (`ck_company_display_name`) and the creator record check use it.
- Residual risk: `schema_info` and `company_profile` have no delete ban, so a delete and re-insert bypasses the fixed `company_id`, and nothing compares the two identities.

**Roles**

- The migrating role needs `CREATE` on schema `public`, for the catalog set as for the company set. The runner grants nothing.
- The migrating role owns the tables, so it can run DDL, disable triggers and truncate; the integrity rules do not protect against it.
- When `workshop_app` runs the migrations it owns the tables, `schema_migrations` included. `workshop_provisioner`, even as owner of the database, then has no rights on them: reading `schema_migrations` fails with `42501` until the owner grants it, and the same holds for writing `schema_info` and `company_profile`.

## Rejections

A rejection reports the SQLSTATE and, for the rules below, the constraint name. Missing values report `23502` and the column; a company code longer than 16 characters reports `22001`.

| SQLSTATE | Meaning |
| --- | --- |
| `23505` | duplicate (`pk_`, `uq_`) |
| `23503` | missing or still referenced record (`fk_`) |
| `23514` | rule broken (`ck_`) |
| `23001` | delete of a protected record (`ck_..._no_delete`) |

"Not blank" means not empty and not only white space. "Number" means not `NaN`.

### Catalog database

| Name | Rule |
| --- | --- |
| `pk_company` | company identity is unique |
| `uq_company_code` | company code is unique |
| `uq_company_database_name` | database name is unique |
| `uq_company_provisioning_operation_id` | a provisioning operation belongs to one company |
| `ck_company_code_form` | company code form |
| `ck_company_status` | reserved, provisioning, ready, failed or retired |
| `ck_company_display_name`, `ck_company_database_name` | not blank |
| `ck_company_code_fixed`, `ck_company_company_id_fixed` | a saved code or identity never changes (trigger) |

The catalog has one view, `company_catalog_reader`, with no rules of its own.

### Company database

| Name | Rule |
| --- | --- |
| `uq_schema_info_single`, `uq_company_profile_single`, `uq_company_creator_record_single` | one identity record each, one creator record |
| `ck_company_creator_record_database_name` | database name not blank |
| `ck_schema_info_version` | version above 0 |
| `ck_company_profile_code_form`, `ck_company_profile_display_name` | company code form; name not blank |
| `pk_account`, `pk_customer`, `pk_vendor`, `pk_item`, `pk_inventory_balance`, `pk_stock_movement`, `pk_journal_entry`, `pk_journal_line`, `pk_sales_invoice`, `pk_sales_invoice_line` | record key is unique |
| `uq_account_code`, `uq_customer_code`, `uq_vendor_code`, `uq_item_code` | code is unique in its record type |
| `ck_account_code_form`, `ck_customer_code_form`, `ck_vendor_code_form`, `ck_item_code_form` | code form |
| `ck_account_name`, `ck_customer_name`, `ck_vendor_name`, `ck_item_description`, `ck_customer_billing_address` | not blank |
| `ck_account_account_type`, `ck_account_normal_side` | allowed account type and normal side |
| `pk_account_mapping`, `ck_account_mapping_role` | one account per role; role is AR, SALES, INVENTORY, COGS or OPENING_BALANCE |
| `ck_customer_terms_days`, `ck_vendor_terms_days`, `ck_sales_invoice_terms_days` | 0 to 365 days |
| `ck_item_selling_price_range`, `ck_item_standard_cost_range` | above 0, at most 9999999999.99 |
| `ck_item_selling_price_scale`, `ck_item_standard_cost_scale` | at most two decimals |
| `ck_inventory_balance_qty` | on hand is never negative |
| `ck_stock_movement_movement_type` | OPENING or SALE |
| `ck_stock_movement_source_type`, `ck_journal_entry_source_type` | OPENING_STOCK or SALES_INVOICE |
| `ck_stock_movement_source_id_form`, `ck_journal_entry_source_id_form` | `source_id` form for its `source_type` |
| `uq_journal_entry_source` | one journal per source |
| `ck_journal_line_one_side` | exactly one of debit and credit is positive, the other 0 |
| `ck_journal_line_amount_number`, `ck_stock_movement_unit_cost_number`, `ck_sales_invoice_total_number` | number |
| `ck_sales_invoice_line_unit_price_snapshot_number`, `ck_sales_invoice_line_unit_cost_snapshot_number`, `ck_sales_invoice_line_line_total_number` | number |
| `uq_sales_invoice_customer_reference` | one normalized reference per customer |
| `uq_sales_invoice_save_operation_id` | a save operation stores one invoice |
| `ck_sales_invoice_reference`, `ck_sales_invoice_reference_norm`, `ck_sales_invoice_request_hash` | not blank |
| `ck_sales_invoice_reference_length`, `ck_sales_invoice_reference_norm_length` | at most 30 characters |
| `ck_sales_invoice_status` | POSTED |
| `uq_sales_invoice_line_line_no`, `ck_sales_invoice_line_line_no` | line number is unique in its invoice and above 0 |
| `ck_sales_invoice_line_quantity` | quantity above 0 |
| `fk_account_mapping_account`, `fk_item_primary_vendor`, `fk_inventory_balance_item`, `fk_stock_movement_item` | referenced account, vendor or item exists |
| `fk_journal_line_journal`, `fk_journal_line_account` | referenced journal and account exist |
| `fk_sales_invoice_customer`, `fk_sales_invoice_line_invoice`, `fk_sales_invoice_line_item` | referenced customer, invoice and item exist |

### Trigger rules

These names are also in the message text, which is all a psqlODBC caller sees.

| Name | Rule |
| --- | --- |
| `ck_journal_balanced` | a journal has lines and equal debits and credits (checked at commit) |
| `ck_company_profile_code_fixed`, `ck_account_code_fixed`, `ck_customer_code_fixed`, `ck_vendor_code_fixed`, `ck_item_code_fixed` | a saved code never changes |
| `ck_sales_invoice_key_fixed`, `ck_schema_info_company_id_fixed`, `ck_company_profile_company_id_fixed` | a saved key or company identity never changes |
| `ck_account_mapping_no_delete`, `ck_sales_invoice_no_delete`, `ck_sales_invoice_line_no_delete`, `ck_stock_movement_no_delete`, `ck_journal_entry_no_delete`, `ck_journal_line_no_delete` | no delete |

## Loading the reference data

`fixtures/reference_workflow.sql` is **test data only**: ALDER, C100 Finch Studio, V200 Kite Supply, P300 Poster Board with 10 on hand and the opening journal, and no invoice. Load it into a migrated, disposable company database that has no company identity yet:

```powershell
psql -v ON_ERROR_STOP=1 -d <company database> -f db/fixtures/reference_workflow.sql
```

It loads all or nothing, so a second load is rejected and changes nothing. It writes no catalog record.

Migrate the database with the runner, not by running the migration files with `psql`: that records no history, and the runner then refuses the database. Company provisioning (WSA-08) provides migration, and `tools/reset-fixtures.ps1` (WSA-07) provides reset.
