using System;
using System.Collections.Generic;
using System.IO;
using Npgsql;
using NpgsqlTypes;
using Workshop.Core.Company;
using Workshop.Data.Connections;

namespace Workshop.Data.Catalog
{
    /// <summary>The catalog company table through Npgsql, with parameterised statements from CatalogSql.</summary>
    public sealed class CatalogRepository : ICatalogRepository
    {
        private readonly ConnectionSettings _settings;
        private readonly DatabaseName _catalog;

        public CatalogRepository(ConnectionSettings settings, DatabaseName catalog)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
        }

        public CatalogRow FindByCode(string code)
        {
            FieldCheck<string> check = CompanyCode.Validate(code);
            if (!check.IsAccepted)
            {
                return null;
            }

            using (NpgsqlConnection connection = Open())
            using (var command = new NpgsqlCommand(CatalogSql.FindByCode, connection))
            {
                command.Parameters.Add(Param("code", NpgsqlDbType.Varchar, check.Value));
                using (NpgsqlDataReader reader = command.ExecuteReader())
                {
                    return reader.Read() ? ReadRow(reader) : null;
                }
            }
        }

        public CatalogRow FindByCompanyId(Guid companyId)
        {
            using (NpgsqlConnection connection = Open())
            using (var command = new NpgsqlCommand(CatalogSql.FindByCompanyId, connection))
            {
                command.Parameters.Add(Param("company_id", NpgsqlDbType.Uuid, companyId));
                using (NpgsqlDataReader reader = command.ExecuteReader())
                {
                    return reader.Read() ? ReadRow(reader) : null;
                }
            }
        }

        public bool Reserve(CatalogRow row, bool takeover)
        {
            try
            {
                return ReserveRow(row, takeover);
            }
            catch (PostgresException ex) when (ex.SqlState == "23514" && FieldFor(ex.ConstraintName) != null)
            {
                throw new CatalogInputRejectedException(FieldFor(ex.ConstraintName), ex.Message);
            }
        }

        private bool ReserveRow(CatalogRow row, bool takeover)
        {
            if (row == null)
            {
                throw new ArgumentNullException(nameof(row));
            }

            if (takeover)
            {
                return ExecuteWith(
                    CatalogSql.ReserveTakeover,
                    Param("company_id", NpgsqlDbType.Uuid, row.CompanyId),
                    Param("operation_id", NpgsqlDbType.Uuid, OperationOf(row)),
                    Param("display_name", NpgsqlDbType.Text, row.DisplayName),
                    Param("first_posting_date", NpgsqlDbType.Date, row.FirstPostingDate)) == 1;
            }

            FieldCheck<string> code = CompanyCode.Validate(row.Code);
            if (!code.IsAccepted)
            {
                throw new ArgumentException(code.Reason, nameof(row));
            }

            return ExecuteWith(
                CatalogSql.ReserveInsert,
                Param("company_id", NpgsqlDbType.Uuid, row.CompanyId),
                Param("code", NpgsqlDbType.Varchar, code.Value),
                Param("display_name", NpgsqlDbType.Text, row.DisplayName),
                Param("database_name", NpgsqlDbType.Text, row.DatabaseName),
                Param("first_posting_date", NpgsqlDbType.Date, row.FirstPostingDate),
                Param("operation_id", NpgsqlDbType.Uuid, OperationOf(row))) == 1;
        }

        public bool MarkProvisioning(Guid companyId, Guid operationId)
        {
            return ExecuteWith(
                CatalogSql.MarkProvisioning,
                Param("company_id", NpgsqlDbType.Uuid, companyId),
                Param("operation_id", NpgsqlDbType.Uuid, operationId)) == 1;
        }

        public bool MarkReady(Guid companyId, Guid operationId, int schemaVersion)
        {
            return ExecuteWith(
                CatalogSql.MarkReady,
                Param("company_id", NpgsqlDbType.Uuid, companyId),
                Param("operation_id", NpgsqlDbType.Uuid, operationId),
                Param("schema_version", NpgsqlDbType.Integer, schemaVersion)) == 1;
        }

        public bool MarkFailed(Guid companyId, Guid operationId, bool clearPointer)
        {
            return ExecuteWith(
                clearPointer ? CatalogSql.MarkFailedClearPointer : CatalogSql.MarkFailedKeepPointer,
                Param("company_id", NpgsqlDbType.Uuid, companyId),
                Param("operation_id", NpgsqlDbType.Uuid, operationId)) == 1;
        }

        public bool ClearPointer(Guid companyId, Guid operationId)
        {
            return ExecuteWith(
                CatalogSql.ClearPointer,
                Param("company_id", NpgsqlDbType.Uuid, companyId),
                Param("operation_id", NpgsqlDbType.Uuid, operationId)) == 1;
        }

        public IReadOnlyList<CatalogRow> ListReady()
        {
            var rows = new List<CatalogRow>();
            using (NpgsqlConnection connection = Open())
            using (var command = new NpgsqlCommand(CatalogSql.ListReady, connection))
            using (NpgsqlDataReader reader = command.ExecuteReader())
            {
                while (reader.Read())
                {
                    rows.Add(ReadRow(reader));
                }
            }

            return rows;
        }

        /// <summary>Maps the catalog CHECK constraints (db/catalog V001) to the input field names used in the Provisioner messages.</summary>
        private static string FieldFor(string constraintName)
        {
            switch (constraintName)
            {
                case "ck_company_code_form":
                    return "code";
                case "ck_company_display_name":
                    return "display name";
                default:
                    return null;
            }
        }

        private static Guid OperationOf(CatalogRow row)
        {
            return row.CreatorOperationId ?? throw new ArgumentException("The row carries no operation identity.", nameof(row));
        }

        private static NpgsqlParameter Param(string name, NpgsqlDbType type, object value)
        {
            return new NpgsqlParameter(name, type) { Value = value ?? DBNull.Value };
        }

        private static CatalogRow ReadRow(NpgsqlDataReader reader)
        {
            return new CatalogRow
            {
                CompanyId = reader.GetGuid(0),
                Code = reader.GetString(1),
                DisplayName = reader.GetString(2),
                FirstPostingDate = reader.GetDateTime(3),
                Status = ParseStatus(reader.GetString(4)),
                CreatorOperationId = reader.IsDBNull(5) ? (Guid?)null : reader.GetGuid(5),
                DatabaseName = reader.GetString(6),
                SchemaVersion = reader.IsDBNull(7) ? (int?)null : reader.GetInt32(7),
            };
        }

        private static ProvisionState ParseStatus(string text)
        {
            switch (text)
            {
                case "reserved":
                    return ProvisionState.Reserved;
                case "provisioning":
                    return ProvisionState.Provisioning;
                case "ready":
                    return ProvisionState.Ready;
                case "failed":
                    return ProvisionState.Failed;
                default:
                    throw new InvalidDataException("Catalog row has a status this build does not map: " + text);
            }
        }

        private int ExecuteWith(string sql, params NpgsqlParameter[] parameters)
        {
            using (NpgsqlConnection connection = Open())
            using (var command = new NpgsqlCommand(sql, connection))
            {
                command.Parameters.AddRange(parameters);
                return command.ExecuteNonQuery();
            }
        }

        private NpgsqlConnection Open()
        {
            return NpgsqlConnectionFactory.Open(_settings, _catalog);
        }
    }
}
