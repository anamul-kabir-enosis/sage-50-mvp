-- Company database, version 3: creator record.

-- The operation that created this database. Provisioning writes it right after CREATE DATABASE, before the first migration, so the
-- statements are idempotent and the migration runner ignores this table when it checks for stray objects. Keep them equal to
-- CompanyProvisionerSql.EnsureCreatorRecordTable.
CREATE TABLE IF NOT EXISTS company_creator_record (
    company_id uuid NOT NULL,
    operation_id uuid NOT NULL,
    database_name text NOT NULL,
    CONSTRAINT ck_company_creator_record_database_name CHECK (database_name COLLATE "C" ~ '^[a-z0-9_]{1,63}$')
);

CREATE UNIQUE INDEX IF NOT EXISTS uq_company_creator_record_single ON company_creator_record ((true));

-- The setup role writes and reads the record; it never updates or deletes it. A role that does not exist yet, or a table owned by
-- another role, gets no grant.
DO $$
BEGIN
    IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'workshop_provisioner')
        AND pg_has_role(current_user, (SELECT relowner FROM pg_class WHERE oid = 'company_creator_record'::regclass), 'USAGE') THEN
        GRANT SELECT, INSERT ON company_creator_record TO workshop_provisioner;
    END IF;
END
$$;

UPDATE schema_info SET version = 3;
