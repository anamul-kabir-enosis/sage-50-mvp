using System;
using Npgsql;
using NpgsqlTypes;
using Workshop.Data.Connections;

namespace Workshop.Data.Provisioning
{
    /// <summary>The creator record in each company database (G-1), written and read through Npgsql, parameterised.</summary>
    public sealed class CreatorRecordStore : ICreatorRecordStore
    {
        private readonly ConnectionSettings _settings;

        public CreatorRecordStore(ConnectionSettings settings)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        public void Write(CreatorRecord record)
        {
            if (record == null)
            {
                throw new ArgumentNullException(nameof(record));
            }

            using (NpgsqlConnection connection = NpgsqlConnectionFactory.Open(_settings, DatabaseName.Create(record.DatabaseName)))
            {
                using (var ensure = new NpgsqlCommand(CompanyProvisionerSql.EnsureCreatorRecordTable, connection))
                {
                    ensure.ExecuteNonQuery();
                }

                using (var command = new NpgsqlCommand(CompanyProvisionerSql.InsertCreatorRecord, connection))
                {
                    command.Parameters.Add(new NpgsqlParameter("company_id", NpgsqlDbType.Uuid) { Value = record.CompanyId });
                    command.Parameters.Add(new NpgsqlParameter("operation_id", NpgsqlDbType.Uuid) { Value = record.OperationId });
                    command.Parameters.Add(new NpgsqlParameter("database_name", NpgsqlDbType.Text) { Value = record.DatabaseName });
                    command.ExecuteNonQuery();
                }
            }
        }

        public CreatorRecord Read(string databaseName)
        {
            using (NpgsqlConnection connection = NpgsqlConnectionFactory.Open(_settings, DatabaseName.Create(databaseName)))
            using (var command = new NpgsqlCommand(CompanyProvisionerSql.ReadCreatorRecord, connection))
            {
                command.Parameters.Add(new NpgsqlParameter("database_name", NpgsqlDbType.Text) { Value = databaseName });
                using (NpgsqlDataReader reader = command.ExecuteReader())
                {
                    if (!reader.Read())
                    {
                        return null;
                    }

                    return new CreatorRecord
                    {
                        CompanyId = reader.GetGuid(0),
                        OperationId = reader.GetGuid(1),
                        DatabaseName = reader.GetString(2),
                    };
                }
            }
        }
    }
}
