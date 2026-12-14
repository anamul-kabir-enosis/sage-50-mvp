-- Catalog database, version 1.

-- Blank is empty or only white space, the set of .NET char.IsWhiteSpace.
CREATE FUNCTION wsa_is_blank(value text) RETURNS boolean
    LANGUAGE sql IMMUTABLE STRICT
    AS $$ SELECT btrim(value, U&'\0009\000A\000B\000C\000D\0020\0085\00A0\1680\2000\2001\2002\2003\2004\2005\2006\2007\2008\2009\200A\2028\2029\202F\205F\3000') = '' $$;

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
    CONSTRAINT ck_company_status CHECK (status IN ('reserved', 'provisioning', 'ready', 'failed', 'retired')),
    CONSTRAINT ck_company_display_name CHECK (NOT wsa_is_blank(display_name)),
    CONSTRAINT ck_company_database_name CHECK (NOT wsa_is_blank(database_name))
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

CREATE TRIGGER tr_company_code_fixed BEFORE UPDATE ON company
    FOR EACH ROW WHEN (NEW.code IS DISTINCT FROM OLD.code)
    EXECUTE FUNCTION wsa_reject('ck_company_code_fixed', '23514');
CREATE TRIGGER tr_company_company_id_fixed BEFORE UPDATE ON company
    FOR EACH ROW WHEN (NEW.company_id IS DISTINCT FROM OLD.company_id)
    EXECUTE FUNCTION wsa_reject('ck_company_company_id_fixed', '23514');

CREATE FUNCTION wsa_set_updated_at() RETURNS trigger LANGUAGE plpgsql AS $$
BEGIN
    NEW.updated_at := now();
    RETURN NEW;
END
$$;

CREATE TRIGGER tr_company_updated_at BEFORE UPDATE ON company
    FOR EACH ROW EXECUTE FUNCTION wsa_set_updated_at();
