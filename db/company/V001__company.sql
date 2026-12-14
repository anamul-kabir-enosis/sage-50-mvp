-- Company database, version 1: structure.

-- Blank is empty or only white space, the set of .NET char.IsWhiteSpace.
CREATE FUNCTION wsa_is_blank(value text) RETURNS boolean
    LANGUAGE sql IMMUTABLE STRICT
    AS $$ SELECT btrim(value, U&'\0009\000A\000B\000C\000D\0020\0085\00A0\1680\2000\2001\2002\2003\2004\2005\2006\2007\2008\2009\200A\2028\2029\202F\205F\3000') = '' $$;

CREATE TABLE schema_info (
    version integer NOT NULL,
    company_id uuid NOT NULL,
    CONSTRAINT ck_schema_info_version CHECK (version > 0)
);

CREATE UNIQUE INDEX uq_schema_info_single ON schema_info ((true));

CREATE TABLE company_profile (
    company_id uuid NOT NULL,
    code varchar(16) NOT NULL,
    display_name text NOT NULL,
    first_posting_date date NOT NULL,
    currency char(3) NOT NULL DEFAULT 'USD',
    CONSTRAINT ck_company_profile_code_form CHECK (code COLLATE "C" ~ '^[A-Z][A-Z0-9]{2,15}$'),
    CONSTRAINT ck_company_profile_display_name CHECK (NOT wsa_is_blank(display_name))
);

CREATE UNIQUE INDEX uq_company_profile_single ON company_profile ((true));

CREATE TABLE account (
    account_id bigint GENERATED ALWAYS AS IDENTITY,
    account_code text NOT NULL,
    name text NOT NULL,
    account_type text NOT NULL,
    normal_side text NOT NULL,
    is_system boolean NOT NULL DEFAULT false,
    CONSTRAINT pk_account PRIMARY KEY (account_id),
    CONSTRAINT uq_account_code UNIQUE (account_code),
    CONSTRAINT ck_account_name CHECK (NOT wsa_is_blank(name)),
    CONSTRAINT ck_account_code_form CHECK (account_code COLLATE "C" ~ '^[A-Z0-9-]{1,20}$'),
    CONSTRAINT ck_account_account_type CHECK (account_type IN ('asset', 'liability', 'equity', 'income', 'expense')),
    CONSTRAINT ck_account_normal_side CHECK (normal_side IN ('debit', 'credit'))
);

CREATE TABLE account_mapping (
    role text NOT NULL,
    account_id bigint NOT NULL,
    CONSTRAINT pk_account_mapping PRIMARY KEY (role),
    CONSTRAINT fk_account_mapping_account FOREIGN KEY (account_id) REFERENCES account (account_id),
    CONSTRAINT ck_account_mapping_role CHECK (role IN ('AR', 'SALES', 'INVENTORY', 'COGS', 'OPENING_BALANCE'))
);

CREATE TABLE customer (
    customer_id bigint GENERATED ALWAYS AS IDENTITY,
    code text NOT NULL,
    name text NOT NULL,
    email text NULL,
    billing_address text NOT NULL,
    terms_days integer NOT NULL,
    is_active boolean NOT NULL DEFAULT true,
    row_version integer NOT NULL DEFAULT 1,
    CONSTRAINT pk_customer PRIMARY KEY (customer_id),
    CONSTRAINT uq_customer_code UNIQUE (code),
    CONSTRAINT ck_customer_name CHECK (NOT wsa_is_blank(name)),
    CONSTRAINT ck_customer_code_form CHECK (code COLLATE "C" ~ '^[A-Z0-9-]{1,20}$'),
    CONSTRAINT ck_customer_billing_address CHECK (NOT wsa_is_blank(billing_address)),
    CONSTRAINT ck_customer_terms_days CHECK (terms_days BETWEEN 0 AND 365)
);

CREATE TABLE vendor (
    vendor_id bigint GENERATED ALWAYS AS IDENTITY,
    code text NOT NULL,
    name text NOT NULL,
    email text NULL,
    address text NULL,
    terms_days integer NOT NULL,
    is_active boolean NOT NULL DEFAULT true,
    row_version integer NOT NULL DEFAULT 1,
    CONSTRAINT pk_vendor PRIMARY KEY (vendor_id),
    CONSTRAINT uq_vendor_code UNIQUE (code),
    CONSTRAINT ck_vendor_name CHECK (NOT wsa_is_blank(name)),
    CONSTRAINT ck_vendor_code_form CHECK (code COLLATE "C" ~ '^[A-Z0-9-]{1,20}$'),
    CONSTRAINT ck_vendor_terms_days CHECK (terms_days BETWEEN 0 AND 365)
);

-- NaN and the infinities fail the range checks: NaN sorts above every number.
CREATE TABLE item (
    item_id bigint GENERATED ALWAYS AS IDENTITY,
    code text NOT NULL,
    description text NOT NULL,
    primary_vendor_id bigint NULL,
    selling_price numeric NOT NULL,
    standard_cost numeric NOT NULL,
    is_active boolean NOT NULL DEFAULT true,
    row_version integer NOT NULL DEFAULT 1,
    CONSTRAINT pk_item PRIMARY KEY (item_id),
    CONSTRAINT uq_item_code UNIQUE (code),
    CONSTRAINT ck_item_description CHECK (NOT wsa_is_blank(description)),
    CONSTRAINT ck_item_code_form CHECK (code COLLATE "C" ~ '^[A-Z0-9-]{1,20}$'),
    CONSTRAINT fk_item_primary_vendor FOREIGN KEY (primary_vendor_id) REFERENCES vendor (vendor_id),
    CONSTRAINT ck_item_selling_price_range CHECK (selling_price > 0 AND selling_price <= 9999999999.99),
    CONSTRAINT ck_item_selling_price_scale CHECK (selling_price = round(selling_price, 2)),
    CONSTRAINT ck_item_standard_cost_range CHECK (standard_cost > 0 AND standard_cost <= 9999999999.99),
    CONSTRAINT ck_item_standard_cost_scale CHECK (standard_cost = round(standard_cost, 2))
);

CREATE TABLE inventory_balance (
    item_id bigint NOT NULL,
    qty_on_hand integer NOT NULL,
    row_version integer NOT NULL DEFAULT 1,
    CONSTRAINT pk_inventory_balance PRIMARY KEY (item_id),
    CONSTRAINT fk_inventory_balance_item FOREIGN KEY (item_id) REFERENCES item (item_id),
    CONSTRAINT ck_inventory_balance_qty CHECK (qty_on_hand >= 0)
);

CREATE TABLE stock_movement (
    movement_id bigint GENERATED ALWAYS AS IDENTITY,
    item_id bigint NOT NULL,
    movement_type text NOT NULL,
    qty_delta integer NOT NULL,
    unit_cost numeric(12,2) NOT NULL,
    source_type text NOT NULL,
    source_id text NOT NULL,
    posted_at timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT pk_stock_movement PRIMARY KEY (movement_id),
    CONSTRAINT fk_stock_movement_item FOREIGN KEY (item_id) REFERENCES item (item_id),
    CONSTRAINT ck_stock_movement_movement_type CHECK (movement_type IN ('OPENING', 'SALE')),
    CONSTRAINT ck_stock_movement_source_type CHECK (source_type IN ('OPENING_STOCK', 'SALES_INVOICE')),
    CONSTRAINT ck_stock_movement_source_id_form CHECK (CASE source_type
        WHEN 'SALES_INVOICE' THEN source_id COLLATE "C" ~ '^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$'
        WHEN 'OPENING_STOCK' THEN source_id COLLATE "C" ~ '^[1-9][0-9]{0,18}$'
        ELSE true END),
    CONSTRAINT ck_stock_movement_unit_cost_number CHECK (unit_cost <> 'NaN')
);

-- Not unique: one invoice writes several movements.
CREATE INDEX ix_stock_movement_source ON stock_movement (source_type, source_id);

CREATE TABLE journal_entry (
    journal_id bigint GENERATED ALWAYS AS IDENTITY,
    entry_date date NOT NULL,
    source_type text NOT NULL,
    source_id text NOT NULL,
    memo text NULL,
    CONSTRAINT pk_journal_entry PRIMARY KEY (journal_id),
    CONSTRAINT uq_journal_entry_source UNIQUE (source_type, source_id),
    CONSTRAINT ck_journal_entry_source_type CHECK (source_type IN ('OPENING_STOCK', 'SALES_INVOICE')),
    CONSTRAINT ck_journal_entry_source_id_form CHECK (CASE source_type
        WHEN 'SALES_INVOICE' THEN source_id COLLATE "C" ~ '^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$'
        WHEN 'OPENING_STOCK' THEN source_id COLLATE "C" ~ '^[1-9][0-9]{0,18}$'
        ELSE true END)
);

CREATE TABLE journal_line (
    line_id bigint GENERATED ALWAYS AS IDENTITY,
    journal_id bigint NOT NULL,
    account_id bigint NOT NULL,
    debit numeric(12,2) NOT NULL DEFAULT 0,
    credit numeric(12,2) NOT NULL DEFAULT 0,
    CONSTRAINT pk_journal_line PRIMARY KEY (line_id),
    CONSTRAINT fk_journal_line_journal FOREIGN KEY (journal_id) REFERENCES journal_entry (journal_id),
    CONSTRAINT fk_journal_line_account FOREIGN KEY (account_id) REFERENCES account (account_id),
    CONSTRAINT ck_journal_line_one_side CHECK (debit >= 0 AND credit >= 0 AND (debit = 0) <> (credit = 0)),
    CONSTRAINT ck_journal_line_amount_number CHECK (debit <> 'NaN' AND credit <> 'NaN')
);

CREATE INDEX ix_journal_line_journal_id ON journal_line (journal_id);

CREATE TABLE sales_invoice (
    invoice_id uuid NOT NULL,
    reference text NOT NULL,
    reference_norm text NOT NULL,
    customer_id bigint NOT NULL,
    posting_date date NOT NULL,
    due_date date NOT NULL,
    terms_days_snapshot integer NOT NULL,
    billing_address_snapshot text NOT NULL,
    total numeric(12,2) NOT NULL,
    status text NOT NULL DEFAULT 'POSTED',
    save_operation_id uuid NOT NULL,
    request_hash text NOT NULL,
    created_at timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT pk_sales_invoice PRIMARY KEY (invoice_id),
    CONSTRAINT fk_sales_invoice_customer FOREIGN KEY (customer_id) REFERENCES customer (customer_id),
    CONSTRAINT uq_sales_invoice_customer_reference UNIQUE (customer_id, reference_norm),
    CONSTRAINT uq_sales_invoice_save_operation_id UNIQUE (save_operation_id),
    CONSTRAINT ck_sales_invoice_reference CHECK (NOT wsa_is_blank(reference)),
    CONSTRAINT ck_sales_invoice_reference_length CHECK (char_length(reference) <= 30),
    CONSTRAINT ck_sales_invoice_reference_norm CHECK (NOT wsa_is_blank(reference_norm)),
    CONSTRAINT ck_sales_invoice_reference_norm_length CHECK (char_length(reference_norm) <= 30),
    CONSTRAINT ck_sales_invoice_request_hash CHECK (NOT wsa_is_blank(request_hash)),
    CONSTRAINT ck_sales_invoice_terms_days CHECK (terms_days_snapshot BETWEEN 0 AND 365),
    CONSTRAINT ck_sales_invoice_total_number CHECK (total <> 'NaN'),
    CONSTRAINT ck_sales_invoice_status CHECK (status = 'POSTED')
);

CREATE INDEX ix_sales_invoice_list ON sales_invoice (posting_date DESC, reference_norm, invoice_id);
CREATE INDEX ix_sales_invoice_customer ON sales_invoice (customer_id);

CREATE TABLE sales_invoice_line (
    line_id bigint GENERATED ALWAYS AS IDENTITY,
    invoice_id uuid NOT NULL,
    line_no integer NOT NULL,
    item_id bigint NOT NULL,
    description_snapshot text NOT NULL,
    quantity integer NOT NULL,
    unit_price_snapshot numeric(12,2) NOT NULL,
    unit_cost_snapshot numeric(12,2) NOT NULL,
    line_total numeric(12,2) NOT NULL,
    CONSTRAINT pk_sales_invoice_line PRIMARY KEY (line_id),
    CONSTRAINT fk_sales_invoice_line_invoice FOREIGN KEY (invoice_id) REFERENCES sales_invoice (invoice_id),
    CONSTRAINT fk_sales_invoice_line_item FOREIGN KEY (item_id) REFERENCES item (item_id),
    CONSTRAINT uq_sales_invoice_line_line_no UNIQUE (invoice_id, line_no),
    CONSTRAINT ck_sales_invoice_line_line_no CHECK (line_no > 0),
    CONSTRAINT ck_sales_invoice_line_quantity CHECK (quantity > 0),
    CONSTRAINT ck_sales_invoice_line_unit_price_snapshot_number CHECK (unit_price_snapshot <> 'NaN'),
    CONSTRAINT ck_sales_invoice_line_unit_cost_snapshot_number CHECK (unit_cost_snapshot <> 'NaN'),
    CONSTRAINT ck_sales_invoice_line_line_total_number CHECK (line_total <> 'NaN')
);

-- Trigger rules carry the rule name as constraint name and in the message, which is all a psqlODBC caller sees.
CREATE FUNCTION wsa_reject() RETURNS trigger LANGUAGE plpgsql AS $$
BEGIN
    RAISE EXCEPTION USING
        ERRCODE = TG_ARGV[1],
        CONSTRAINT = TG_ARGV[0],
        TABLE = TG_TABLE_NAME,
        MESSAGE = format('%s: %s on %s is not allowed', TG_ARGV[0], TG_OP, TG_TABLE_NAME);
END
$$;

CREATE TRIGGER tr_sales_invoice_key_fixed BEFORE UPDATE ON sales_invoice
    FOR EACH ROW WHEN (NEW.invoice_id IS DISTINCT FROM OLD.invoice_id)
    EXECUTE FUNCTION wsa_reject('ck_sales_invoice_key_fixed', '23514');

CREATE FUNCTION wsa_check_journal_balance() RETURNS trigger LANGUAGE plpgsql AS $$
DECLARE
    affected bigint[] := '{}';
    journal bigint;
BEGIN
    IF TG_OP <> 'DELETE' THEN
        affected := affected || NEW.journal_id;
    END IF;
    IF TG_OP <> 'INSERT' THEN
        affected := affected || OLD.journal_id;
    END IF;

    FOR journal IN SELECT DISTINCT a.id FROM unnest(affected) AS a (id) ORDER BY a.id LOOP
        -- Journal row first: under read committed the sums then include another writer's committed lines.
        PERFORM 1 FROM public.journal_entry WHERE journal_id = journal FOR NO KEY UPDATE;
        IF (SELECT count(*) = 0 OR sum(debit) <> sum(credit) FROM public.journal_line WHERE journal_id = journal) THEN
            RAISE EXCEPTION USING
                ERRCODE = '23514',
                CONSTRAINT = 'ck_journal_balanced',
                TABLE = 'journal_entry',
                MESSAGE = format('ck_journal_balanced: journal %s needs lines with equal debits and credits', journal);
        END IF;
    END LOOP;
    RETURN NULL;
END
$$;

CREATE CONSTRAINT TRIGGER tr_journal_entry_balance AFTER INSERT ON journal_entry
    DEFERRABLE INITIALLY DEFERRED FOR EACH ROW EXECUTE FUNCTION wsa_check_journal_balance();
CREATE CONSTRAINT TRIGGER tr_journal_line_balance AFTER INSERT OR UPDATE OR DELETE ON journal_line
    DEFERRABLE INITIALLY DEFERRED FOR EACH ROW EXECUTE FUNCTION wsa_check_journal_balance();

CREATE TRIGGER tr_account_mapping_no_delete BEFORE DELETE ON account_mapping
    FOR EACH ROW EXECUTE FUNCTION wsa_reject('ck_account_mapping_no_delete', '23001');
CREATE TRIGGER tr_sales_invoice_no_delete BEFORE DELETE ON sales_invoice
    FOR EACH ROW EXECUTE FUNCTION wsa_reject('ck_sales_invoice_no_delete', '23001');
CREATE TRIGGER tr_sales_invoice_line_no_delete BEFORE DELETE ON sales_invoice_line
    FOR EACH ROW EXECUTE FUNCTION wsa_reject('ck_sales_invoice_line_no_delete', '23001');
CREATE TRIGGER tr_stock_movement_no_delete BEFORE DELETE ON stock_movement
    FOR EACH ROW EXECUTE FUNCTION wsa_reject('ck_stock_movement_no_delete', '23001');
CREATE TRIGGER tr_journal_entry_no_delete BEFORE DELETE ON journal_entry
    FOR EACH ROW EXECUTE FUNCTION wsa_reject('ck_journal_entry_no_delete', '23001');
CREATE TRIGGER tr_journal_line_no_delete BEFORE DELETE ON journal_line
    FOR EACH ROW EXECUTE FUNCTION wsa_reject('ck_journal_line_no_delete', '23001');

CREATE TRIGGER tr_company_profile_code_fixed BEFORE UPDATE ON company_profile
    FOR EACH ROW WHEN (NEW.code IS DISTINCT FROM OLD.code)
    EXECUTE FUNCTION wsa_reject('ck_company_profile_code_fixed', '23514');
CREATE TRIGGER tr_account_code_fixed BEFORE UPDATE ON account
    FOR EACH ROW WHEN (NEW.account_code IS DISTINCT FROM OLD.account_code)
    EXECUTE FUNCTION wsa_reject('ck_account_code_fixed', '23514');
CREATE TRIGGER tr_customer_code_fixed BEFORE UPDATE ON customer
    FOR EACH ROW WHEN (NEW.code IS DISTINCT FROM OLD.code)
    EXECUTE FUNCTION wsa_reject('ck_customer_code_fixed', '23514');
CREATE TRIGGER tr_vendor_code_fixed BEFORE UPDATE ON vendor
    FOR EACH ROW WHEN (NEW.code IS DISTINCT FROM OLD.code)
    EXECUTE FUNCTION wsa_reject('ck_vendor_code_fixed', '23514');
CREATE TRIGGER tr_item_code_fixed BEFORE UPDATE ON item
    FOR EACH ROW WHEN (NEW.code IS DISTINCT FROM OLD.code)
    EXECUTE FUNCTION wsa_reject('ck_item_code_fixed', '23514');
CREATE TRIGGER tr_schema_info_company_id_fixed BEFORE UPDATE ON schema_info
    FOR EACH ROW WHEN (NEW.company_id IS DISTINCT FROM OLD.company_id)
    EXECUTE FUNCTION wsa_reject('ck_schema_info_company_id_fixed', '23514');
CREATE TRIGGER tr_company_profile_company_id_fixed BEFORE UPDATE ON company_profile
    FOR EACH ROW WHEN (NEW.company_id IS DISTINCT FROM OLD.company_id)
    EXECUTE FUNCTION wsa_reject('ck_company_profile_company_id_fixed', '23514');

-- The database owns the record version, whatever the writer sends; writers only compare the one they read.
CREATE FUNCTION wsa_advance_row_version() RETURNS trigger LANGUAGE plpgsql AS $$
BEGIN
    NEW.row_version := OLD.row_version + 1;
    RETURN NEW;
END
$$;

CREATE TRIGGER tr_customer_row_version BEFORE UPDATE ON customer
    FOR EACH ROW EXECUTE FUNCTION wsa_advance_row_version();
CREATE TRIGGER tr_vendor_row_version BEFORE UPDATE ON vendor
    FOR EACH ROW EXECUTE FUNCTION wsa_advance_row_version();
CREATE TRIGGER tr_item_row_version BEFORE UPDATE ON item
    FOR EACH ROW EXECUTE FUNCTION wsa_advance_row_version();
CREATE TRIGGER tr_inventory_balance_row_version BEFORE UPDATE ON inventory_balance
    FOR EACH ROW EXECUTE FUNCTION wsa_advance_row_version();
