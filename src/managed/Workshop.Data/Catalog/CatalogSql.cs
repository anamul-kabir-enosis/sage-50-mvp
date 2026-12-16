namespace Workshop.Data.Catalog
{
    /// <summary>Catalog statements, all parameterised. The creator pointer column is provisioning_operation_id (G-2, CC-1).</summary>
    public static class CatalogSql
    {
        public const string FindByCode =
            "SELECT company_id, code, display_name, first_posting_date, status, provisioning_operation_id, database_name, schema_version "
            + "FROM company WHERE code = @code";

        public const string FindByCompanyId =
            "SELECT company_id, code, display_name, first_posting_date, status, provisioning_operation_id, database_name, schema_version "
            + "FROM company WHERE company_id = @company_id";

        public const string ReserveInsert =
            "INSERT INTO company (company_id, code, display_name, database_name, status, first_posting_date, provisioning_operation_id) "
            + "VALUES (@company_id, @code, @display_name, @database_name, 'reserved', @first_posting_date, @operation_id) "
            + "ON CONFLICT DO NOTHING";

        public const string ReserveTakeover =
            "UPDATE company SET status = 'reserved', provisioning_operation_id = @operation_id, display_name = @display_name, first_posting_date = @first_posting_date "
            + "WHERE company_id = @company_id AND status = 'failed' AND provisioning_operation_id IS NULL";

        public const string MarkProvisioning =
            "UPDATE company SET status = 'provisioning' "
            + "WHERE company_id = @company_id AND provisioning_operation_id = @operation_id AND status = 'reserved'";

        public const string MarkReady =
            "UPDATE company SET status = 'ready', schema_version = @schema_version, provisioning_operation_id = NULL "
            + "WHERE company_id = @company_id AND provisioning_operation_id = @operation_id AND status = 'provisioning'";

        public const string MarkFailedKeepPointer =
            "UPDATE company SET status = 'failed' "
            + "WHERE company_id = @company_id AND provisioning_operation_id = @operation_id AND status IN ('reserved', 'provisioning')";

        public const string MarkFailedClearPointer =
            "UPDATE company SET status = 'failed', provisioning_operation_id = NULL "
            + "WHERE company_id = @company_id AND provisioning_operation_id = @operation_id AND status IN ('reserved', 'provisioning')";

        public const string ClearPointer =
            "UPDATE company SET provisioning_operation_id = NULL "
            + "WHERE company_id = @company_id AND provisioning_operation_id = @operation_id AND status = 'failed'";

        public const string ListReady =
            "SELECT company_id, code, display_name, first_posting_date, status, provisioning_operation_id, database_name, schema_version "
            + "FROM company WHERE status = 'ready' ORDER BY code, company_id";
    }
}
