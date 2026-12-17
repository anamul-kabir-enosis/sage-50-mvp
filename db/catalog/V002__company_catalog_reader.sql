-- Catalog database, version 2: read-only company view for session open.

-- No provisioning_operation_id: the creator pointer is a provisioning detail, not something a reader needs.
CREATE VIEW company_catalog_reader AS
    SELECT company_id, code, display_name, first_posting_date, status, database_name, schema_version
    FROM company;

-- Readers get SELECT only. A role that does not exist yet gets no grant.
DO $$
DECLARE
    reader text;
BEGIN
    FOREACH reader IN ARRAY ARRAY['workshop_app', 'workshop_provisioner'] LOOP
        IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = reader) THEN
            EXECUTE format('GRANT SELECT ON company_catalog_reader TO %I', reader);
        END IF;
    END LOOP;
END
$$;
