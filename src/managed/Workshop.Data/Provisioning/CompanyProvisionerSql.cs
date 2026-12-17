namespace Workshop.Data.Provisioning
{
    /// <summary>Company-database statements, all parameterised. Scanned by DatabaseCreatorTests for force or terminate words.</summary>
    public static class CompanyProvisionerSql
    {
        public const string InsertProfile =
            "INSERT INTO company_profile (company_id, code, display_name, first_posting_date) "
            + "VALUES (@company_id, @code, @display_name, @first_posting_date)";

        public const string InsertSchemaInfo =
            "INSERT INTO schema_info (version, company_id) SELECT max(version), @company_id FROM schema_migrations";

        public const string ReadSchemaVersion = "SELECT version FROM schema_info";

        public const string ReadRoleCodes = "SELECT role FROM account_mapping ORDER BY role";

        public const string ReadCompanyIdentity = "SELECT company_id FROM company_profile";

        /// <summary>Creates the creator record table before the first migration. Must match db/company V003; a test compares the two.</summary>
        public const string EnsureCreatorRecordTable =
            "CREATE TABLE IF NOT EXISTS company_creator_record ("
            + "company_id uuid NOT NULL, operation_id uuid NOT NULL, database_name text NOT NULL, "
            + "CONSTRAINT ck_company_creator_record_database_name CHECK (database_name COLLATE \"C\" ~ '^[a-z0-9_]{1,63}$')); "
            + "CREATE UNIQUE INDEX IF NOT EXISTS uq_company_creator_record_single ON company_creator_record ((true))";

        public const string InsertCreatorRecord =
            "INSERT INTO company_creator_record (company_id, operation_id, database_name) "
            + "VALUES (@company_id, @operation_id, @database_name)";

        public const string ReadCreatorRecord =
            "SELECT company_id, operation_id, database_name FROM company_creator_record WHERE database_name = @database_name";
    }
}
