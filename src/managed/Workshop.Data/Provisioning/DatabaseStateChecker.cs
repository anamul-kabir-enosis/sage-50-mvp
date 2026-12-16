using System;
using Npgsql;
using NpgsqlTypes;
using Workshop.Core.Company;
using Workshop.Data.Connections;

namespace Workshop.Data.Provisioning
{
    /// <summary>The parameterised catalog lookup of the server database list.</summary>
    public static class DatabaseStateSql
    {
        public const string Exists = "SELECT COUNT(*) FROM pg_catalog.pg_database WHERE datname = @database_name";
    }

    /// <summary>Checks a database name against the server list, bounded by ProvisionOptions.StepTimeout. Any failure is Unknown.</summary>
    public sealed class DatabaseStateChecker : IDatabaseStateChecker
    {
        private static readonly DatabaseName Maintenance = DatabaseName.Create("postgres");

        private readonly ConnectionSettings _settings;
        private readonly int _timeoutSeconds;

        public DatabaseStateChecker(ConnectionSettings settings, ProvisionOptions options)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }

            _timeoutSeconds = Math.Max(1, (int)Math.Ceiling(options.StepTimeout.TotalSeconds));
        }

        public DatabaseState Check(DatabaseName database)
        {
            if (database == null)
            {
                throw new ArgumentNullException(nameof(database));
            }

            try
            {
                using (NpgsqlConnection connection = NpgsqlConnectionFactory.Open(_settings, Maintenance))
                using (var command = new NpgsqlCommand(DatabaseStateSql.Exists, connection))
                {
                    command.CommandTimeout = _timeoutSeconds;
                    command.Parameters.Add(new NpgsqlParameter("database_name", NpgsqlDbType.Text) { Value = database.Value });
                    long count = (long)command.ExecuteScalar();
                    return count > 0 ? DatabaseState.Exists : DatabaseState.Absent;
                }
            }
            catch (Exception)
            {
                return DatabaseState.Unknown;
            }
        }
    }
}
