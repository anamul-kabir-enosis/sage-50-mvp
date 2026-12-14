-- Fictional reference data for one company database: ALDER with C100, V200, P300 and its opening stock.
-- Test data only; the application does not ship it. Load it into a migrated, disposable company database that has
-- no company identity yet:
--   psql -v ON_ERROR_STOP=1 -d <company database> -f db/fixtures/reference_workflow.sql
-- One transaction: a second load, or a record that already exists, leaves the database unchanged.
BEGIN;

INSERT INTO schema_info (version, company_id) VALUES (2, 'c3f6c619-76c0-4ce8-ab6c-80052b2fdd22');
INSERT INTO company_profile (company_id, code, display_name, first_posting_date, currency)
    VALUES ('c3f6c619-76c0-4ce8-ab6c-80052b2fdd22', 'ALDER', 'Alder Workshop', '2026-01-01', 'USD');

INSERT INTO customer (code, name, billing_address, terms_days)
    VALUES ('C100', 'Finch Studio', '18 Meadow Way', 30);
INSERT INTO vendor (code, name, email, terms_days)
    VALUES ('V200', 'Kite Supply', 'orders@kite-supply.example', 15);
INSERT INTO item (code, description, primary_vendor_id, selling_price, standard_cost)
    SELECT 'P300', 'Poster Board', vendor_id, 12.50, 5.00 FROM vendor WHERE code = 'V200';

-- Opening stock: 10 on hand at 5.00, debit Stock on Hand and credit Opening Balance Equity with 50.00.
INSERT INTO inventory_balance (item_id, qty_on_hand)
    SELECT item_id, 10 FROM item WHERE code = 'P300';
INSERT INTO stock_movement (item_id, movement_type, qty_delta, unit_cost, source_type, source_id, posted_at)
    SELECT item_id, 'OPENING', 10, 5.00, 'OPENING_STOCK', item_id::text, '2026-01-01T00:00:00Z'
    FROM item WHERE code = 'P300';
INSERT INTO journal_entry (entry_date, source_type, source_id, memo)
    SELECT '2026-01-01', 'OPENING_STOCK', item_id::text, 'Opening stock P300'
    FROM item WHERE code = 'P300';
INSERT INTO journal_line (journal_id, account_id, debit, credit)
    SELECT journal_entry.journal_id, account_mapping.account_id, side.debit, side.credit
    FROM (VALUES ('INVENTORY', 50.00, 0.00), ('OPENING_BALANCE', 0.00, 50.00)) AS side (role, debit, credit)
    JOIN account_mapping ON account_mapping.role = side.role
    JOIN item ON item.code = 'P300'
    JOIN journal_entry ON journal_entry.source_type = 'OPENING_STOCK' AND journal_entry.source_id = item.item_id::text;

COMMIT;
