using System;
using Npgsql;
using Workshop.Data.Connections;

namespace Workshop.Data.Tests.Fixtures
{
    public sealed class DropRefusedException : Exception
    {
        public DropRefusedException(string message)
            : base(message)
        {
        }
    }

    public static class DbStatements
    {
        public static string CreateDatabase(DatabaseName name)
        {
            return "CREATE DATABASE " + name.QuotedIdentifier();
        }

        public static string DropDatabase(DatabaseName name)
        {
            return "DROP DATABASE " + name.QuotedIdentifier();
        }
    }

    /// <summary>A throw-away database that is dropped on dispose.</summary>
    public sealed class PgTestDatabase : IDisposable
    {
        private readonly ConnectionSettings provisioner;
        private bool dropped;

        private PgTestDatabase(ConnectionSettings provisioner, DatabaseName name)
        {
            this.provisioner = provisioner;
            Name = name;
        }

        public DatabaseName Name { get; }

        public static PgTestDatabase Create(ConnectionSettings provisioner)
        {
            var prefix = Environment.GetEnvironmentVariable("WSA_TEST_DB_PREFIX");
            return Create(provisioner, string.IsNullOrEmpty(prefix) ? DropPolicy.TestPrefix : prefix);
        }

        public static PgTestDatabase Create(ConnectionSettings provisioner, string prefix)
        {
            var name = DatabaseName.Create(prefix + Guid.NewGuid().ToString("N").Substring(0, 8));

            // A database that could not be dropped again is never created.
            if (!name.Value.StartsWith(DropPolicy.TestPrefix, StringComparison.Ordinal) || !DropPolicy.IsDroppable(name.Value))
            {
                throw new ArgumentException("The test database prefix must start with " + DropPolicy.TestPrefix + ".", nameof(prefix));
            }

            using (var connection = OpenMaintenance(provisioner))
            using (var command = new NpgsqlCommand(DbStatements.CreateDatabase(name), connection))
            {
                command.ExecuteNonQuery();
            }

            return new PgTestDatabase(provisioner, name);
        }

        public static void Drop(ConnectionSettings provisioner, DatabaseName name)
        {
            if (!DropPolicy.IsDroppable(name.Value))
            {
                throw new DropRefusedException(DropPolicy.RefusalMessage(name.Value));
            }

            using (var connection = OpenMaintenance(provisioner))
            {
                using (var lookup = NameCommand(connection, "select 1 from pg_database where datname = @name", name))
                {
                    if (lookup.ExecuteScalar() == null)
                    {
                        return;
                    }
                }

                const string terminate = "select pg_terminate_backend(pid) from pg_stat_activity "
                    + "where datname = @name and usename = current_user and pid <> pg_backend_pid()";
                using (var command = NameCommand(connection, terminate, name))
                {
                    command.ExecuteNonQuery();
                }

                using (var command = new NpgsqlCommand(DbStatements.DropDatabase(name), connection))
                {
                    command.ExecuteNonQuery();
                }
            }
        }

        public void Dispose()
        {
            if (!dropped)
            {
                Drop(provisioner, Name);
                dropped = true;
            }
        }

        private static NpgsqlConnection OpenMaintenance(ConnectionSettings provisioner)
        {
            return NpgsqlConnectionFactory.Open(provisioner, DatabaseName.Create("postgres"));
        }

        private static NpgsqlCommand NameCommand(NpgsqlConnection connection, string sql, DatabaseName name)
        {
            var command = new NpgsqlCommand(sql, connection);
            command.Parameters.AddWithValue("name", name.Value);
            return command;
        }
    }
}
