using System;
using System.Globalization;
using Npgsql;
using Workshop.Data.Connections;

namespace Workshop.Data.Provisioning
{
    /// <summary>An admin connection that runs each statement in autocommit mode (R-5).</summary>
    public interface IAdminConnection
    {
        bool InTransaction { get; }

        void Execute(string commandText);
    }

    /// <summary>CREATE and DROP DATABASE text. Neither statement takes FORCE or terminates other sessions (FR-011, FR-022).</summary>
    public static class DatabaseCreatorSql
    {
        public const string CreateTemplate = "CREATE DATABASE {0}";

        public const string DropTemplate = "DROP DATABASE {0}";

        public static string Create(DatabaseName name)
        {
            return string.Format(CultureInfo.InvariantCulture, CreateTemplate, name.QuotedIdentifier());
        }

        public static string Drop(DatabaseName name)
        {
            return string.Format(CultureInfo.InvariantCulture, DropTemplate, name.QuotedIdentifier());
        }
    }

    /// <summary>Creates and drops company databases on an autocommit admin connection.</summary>
    public sealed class DatabaseCreator
    {
        private readonly IAdminConnection _admin;

        public DatabaseCreator(IAdminConnection admin)
        {
            _admin = admin ?? throw new ArgumentNullException(nameof(admin));
        }

        public void Create(DatabaseName name)
        {
            Execute(DatabaseCreatorSql.Create(name), name);
        }

        public void Drop(DatabaseName name)
        {
            Execute(DatabaseCreatorSql.Drop(name), name);
        }

        /// <summary>Drops the database only when its creator record equals this operation and the name matches the row (FR-011). Returns false and drops nothing otherwise.</summary>
        public bool DropOwned(DatabaseName name, string rowDatabaseName, Guid operationId, CreatorRecord record)
        {
            if (name == null)
            {
                throw new ArgumentNullException(nameof(name));
            }

            if (record == null
                || record.OperationId != operationId
                || !string.Equals(record.DatabaseName, name.Value, StringComparison.Ordinal)
                || !string.Equals(rowDatabaseName, name.Value, StringComparison.Ordinal))
            {
                return false;
            }

            Execute(DatabaseCreatorSql.Drop(name), name);
            return true;
        }

        private void Execute(string statement, DatabaseName name)
        {
            if (name == null)
            {
                throw new ArgumentNullException(nameof(name));
            }

            if (_admin.InTransaction)
            {
                throw new InvalidOperationException("Database statements must run outside a transaction: " + statement);
            }

            _admin.Execute(statement);
        }
    }

    /// <summary>The Npgsql admin connection. It connects to the maintenance database and never begins a transaction.</summary>
    public sealed class NpgsqlAdminConnection : IAdminConnection
    {
        private static readonly DatabaseName Maintenance = DatabaseName.Create("postgres");

        private readonly ConnectionSettings _settings;

        public NpgsqlAdminConnection(ConnectionSettings settings)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        public bool InTransaction => false;

        public void Execute(string commandText)
        {
            using (NpgsqlConnection connection = NpgsqlConnectionFactory.Open(_settings, Maintenance))
            using (var command = new NpgsqlCommand(commandText, connection))
            {
                command.ExecuteNonQuery();
            }
        }
    }
}
