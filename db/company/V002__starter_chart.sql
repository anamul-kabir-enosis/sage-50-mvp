-- Company database, version 2: starter chart.

INSERT INTO account (account_code, name, account_type, normal_side, is_system) VALUES
    ('1100', 'Trade Receivables', 'asset', 'debit', true),
    ('1300', 'Stock on Hand', 'asset', 'debit', true),
    ('3900', 'Opening Balance Equity', 'equity', 'credit', true),
    ('4000', 'Product Sales', 'income', 'credit', true),
    ('5000', 'Cost of Goods Sold', 'expense', 'debit', true);

INSERT INTO account_mapping (role, account_id)
SELECT chart.role, account.account_id
FROM (VALUES ('AR', '1100'), ('SALES', '4000'), ('INVENTORY', '1300'), ('COGS', '5000'), ('OPENING_BALANCE', '3900'))
    AS chart (role, account_code)
JOIN account ON account.account_code = chart.account_code;

-- A fresh database has no row yet; provisioning writes it.
UPDATE schema_info SET version = 2;
