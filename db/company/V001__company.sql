-- Company database, version 1: structure.

CREATE TABLE schema_info (
    version integer NOT NULL,
    company_id uuid NOT NULL
);

CREATE TABLE company_profile (
    company_id uuid NOT NULL,
    code varchar(16) NOT NULL,
    display_name text NOT NULL,
    first_posting_date date NOT NULL,
    currency char(3) NOT NULL DEFAULT 'USD'
);

CREATE TABLE account (
    account_id bigint GENERATED ALWAYS AS IDENTITY,
    account_code text NOT NULL,
    name text NOT NULL,
    account_type text NOT NULL,
    normal_side text NOT NULL,
    is_system boolean NOT NULL DEFAULT false,
    CONSTRAINT pk_account PRIMARY KEY (account_id)
);

CREATE TABLE account_mapping (
    role text NOT NULL,
    account_id bigint NOT NULL,
    CONSTRAINT pk_account_mapping PRIMARY KEY (role)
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
    CONSTRAINT pk_customer PRIMARY KEY (customer_id)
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
    CONSTRAINT pk_vendor PRIMARY KEY (vendor_id)
);

CREATE TABLE item (
    item_id bigint GENERATED ALWAYS AS IDENTITY,
    code text NOT NULL,
    description text NOT NULL,
    primary_vendor_id bigint NULL,
    selling_price numeric NOT NULL,
    standard_cost numeric NOT NULL,
    is_active boolean NOT NULL DEFAULT true,
    row_version integer NOT NULL DEFAULT 1,
    CONSTRAINT pk_item PRIMARY KEY (item_id)
);

CREATE TABLE inventory_balance (
    item_id bigint NOT NULL,
    qty_on_hand integer NOT NULL,
    row_version integer NOT NULL DEFAULT 1,
    CONSTRAINT pk_inventory_balance PRIMARY KEY (item_id)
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
    CONSTRAINT pk_stock_movement PRIMARY KEY (movement_id)
);

-- Not unique: one invoice writes several movements.
CREATE INDEX ix_stock_movement_source ON stock_movement (source_type, source_id);

CREATE TABLE journal_entry (
    journal_id bigint GENERATED ALWAYS AS IDENTITY,
    entry_date date NOT NULL,
    source_type text NOT NULL,
    source_id text NOT NULL,
    memo text NULL,
    CONSTRAINT pk_journal_entry PRIMARY KEY (journal_id)
);

CREATE TABLE journal_line (
    line_id bigint GENERATED ALWAYS AS IDENTITY,
    journal_id bigint NOT NULL,
    account_id bigint NOT NULL,
    debit numeric(12,2) NOT NULL DEFAULT 0,
    credit numeric(12,2) NOT NULL DEFAULT 0,
    CONSTRAINT pk_journal_line PRIMARY KEY (line_id)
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
    CONSTRAINT pk_sales_invoice PRIMARY KEY (invoice_id)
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
    CONSTRAINT pk_sales_invoice_line PRIMARY KEY (line_id)
);
