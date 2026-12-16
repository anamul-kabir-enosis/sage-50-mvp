using System;
using System.Collections.Generic;
using System.Globalization;
using Npgsql;
using Workshop.Data.Connections;

namespace Workshop.Data.Provisioning
{
    /// <summary>Read-only validation reads of one company database through Npgsql.</summary>
    public sealed class CompanyDatabaseReader : ICompanyDatabaseReader
    {
        private readonly ConnectionSettings _settings;
        private readonly DatabaseName _database;

        public CompanyDatabaseReader(ConnectionSettings settings, DatabaseName database)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _database = database ?? throw new ArgumentNullException(nameof(database));
        }

        public int? ReadSchemaVersion()
        {
            object value = ExecuteScalar(CompanyProvisionerSql.ReadSchemaVersion);
            return value == null || value == DBNull.Value ? (int?)null : Convert.ToInt32(value, CultureInfo.InvariantCulture);
        }

        public IReadOnlyList<string> ReadRoleCodes()
        {
            var roles = new List<string>();
            using (NpgsqlConnection connection = NpgsqlConnectionFactory.Open(_settings, _database))
            using (var command = new NpgsqlCommand(CompanyProvisionerSql.ReadRoleCodes, connection))
            using (NpgsqlDataReader reader = command.ExecuteReader())
            {
                while (reader.Read())
                {
                    roles.Add(reader.GetString(0));
                }
            }

            return roles;
        }

        public Guid? ReadCompanyIdentity()
        {
            object value = ExecuteScalar(CompanyProvisionerSql.ReadCompanyIdentity);
            return value == null || value == DBNull.Value ? (Guid?)null : (Guid)value;
        }

        private object ExecuteScalar(string sql)
        {
            using (NpgsqlConnection connection = NpgsqlConnectionFactory.Open(_settings, _database))
            using (var command = new NpgsqlCommand(sql, connection))
            {
                return command.ExecuteScalar();
            }
        }
    }
}
