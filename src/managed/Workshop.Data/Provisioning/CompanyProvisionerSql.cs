namespace Workshop.Data.Provisioning
{
    /// <summary>Company-database statements, all parameterised. Scanned by DatabaseCreatorTests for force or terminate words.</summary>
    public static class CompanyProvisionerSql
    {
        public const string InsertProfile =
            "INSERT INTO company_profile (company_id, code, display_name, first_posting_date) "
            + "VALUES (@company_id, @code, @display_name, @first_posting_date)";

        public const string ReadSchemaVersion = "SELECT version FROM schema_info";

        public const string ReadRoleCodes = "SELECT role FROM account_mapping ORDER BY role";

        public const string ReadCompanyIdentity = "SELECT company_id FROM company_profile";

        public const string InsertCreatorRecord =
            "INSERT INTO company_creator_record (company_id, operation_id, database_name) "
            + "VALUES (@company_id, @operation_id, @database_name)";

        public const string ReadCreatorRecord =
            "SELECT company_id, operation_id, database_name FROM company_creator_record WHERE database_name = @database_name";
    }
}
