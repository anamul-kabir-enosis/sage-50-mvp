-- Catalog database, version 1.

CREATE TABLE company (
    company_id uuid NOT NULL,
    code varchar(16) NOT NULL,
    display_name text NOT NULL,
    database_name text NOT NULL,
    status text NOT NULL,
    first_posting_date date NOT NULL,
    schema_version integer NULL,
    provisioning_operation_id uuid NULL,
    created_at timestamptz NOT NULL DEFAULT now(),
    updated_at timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT pk_company PRIMARY KEY (company_id),
    CONSTRAINT uq_company_code UNIQUE (code),
    CONSTRAINT uq_company_database_name UNIQUE (database_name),
    CONSTRAINT uq_company_provisioning_operation_id UNIQUE (provisioning_operation_id),
    CONSTRAINT ck_company_code_form CHECK (code COLLATE "C" ~ '^[A-Z][A-Z0-9]{2,15}$'),
    CONSTRAINT ck_company_status CHECK (status IN ('reserved', 'provisioning', 'ready', 'failed', 'retired'))
);
