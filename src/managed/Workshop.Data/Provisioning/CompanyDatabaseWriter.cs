using System;
using Npgsql;
using NpgsqlTypes;
using Workshop.Data.Connections;

namespace Workshop.Data.Provisioning
{
    /// <summary>The schema_info and company_profile inserts through Npgsql, parameterised, in one transaction. The version is the highest applied migration.</summary>
    public sealed class CompanyDatabaseWriter : ICompanyDatabaseWriter
    {
        private readonly ConnectionSettings _settings;
        private readonly DatabaseName _database;

        public CompanyDatabaseWriter(ConnectionSettings settings, DatabaseName database)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _database = database ?? throw new ArgumentNullException(nameof(database));
        }

        public void InsertProfile(Guid companyId, string code, string displayName, DateTime firstPostingDate)
        {
            using (NpgsqlConnection connection = NpgsqlConnectionFactory.Open(_settings, _database))
            using (NpgsqlTransaction transaction = connection.BeginTransaction())
            {
                using (var schema = new NpgsqlCommand(CompanyProvisionerSql.InsertSchemaInfo, connection, transaction))
                {
                    schema.Parameters.Add(new NpgsqlParameter("company_id", NpgsqlDbType.Uuid) { Value = companyId });
                    schema.ExecuteNonQuery();
                }

                using (var command = new NpgsqlCommand(CompanyProvisionerSql.InsertProfile, connection, transaction))
                {
                    command.Parameters.Add(new NpgsqlParameter("company_id", NpgsqlDbType.Uuid) { Value = companyId });
                    command.Parameters.Add(new NpgsqlParameter("code", NpgsqlDbType.Varchar) { Value = code });
                    command.Parameters.Add(new NpgsqlParameter("display_name", NpgsqlDbType.Text) { Value = displayName });
                    command.Parameters.Add(new NpgsqlParameter("first_posting_date", NpgsqlDbType.Date)
                    {
                        Value = DateTime.SpecifyKind(firstPostingDate.Date, DateTimeKind.Unspecified),
                    });
                    command.ExecuteNonQuery();
                }

                transaction.Commit();
            }
        }
    }
}
