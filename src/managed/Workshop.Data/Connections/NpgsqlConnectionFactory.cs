using System;
using Npgsql;

namespace Workshop.Data.Connections
{
    public static class NpgsqlConnectionFactory
    {
        public static string BuildConnectionString(ConnectionSettings settings, DatabaseName database)
        {
            var builder = new NpgsqlConnectionStringBuilder
            {
                Host = settings.Host,
                Port = settings.Port,
                Database = database.Value,
                Username = settings.Role,
                Password = settings.Password,
                Timeout = settings.ConnectTimeoutSeconds
            };
            if (!string.IsNullOrEmpty(settings.SessionTimeZone))
            {
                builder.Options = "-c TimeZone=" + settings.SessionTimeZone;
            }

            return builder.ConnectionString;
        }

        public static string Redact(string text, string password)
        {
            return ConnectionError.Redact(text, password);
        }

        public static NpgsqlConnection Open(ConnectionSettings settings, DatabaseName database)
        {
            var connection = new NpgsqlConnection(BuildConnectionString(settings, database));
            try
            {
                connection.Open();
                return connection;
            }
            catch (Exception failure)
            {
                connection.Dispose();
                var kind = ConnectionError.Map(failure);
                throw new DbConnectionException(kind, Describe(kind, failure, settings), settings.Role, settings.Host, settings.Port, failure);
            }
        }

        private static string Describe(ConnectionErrorKind kind, Exception failure, ConnectionSettings settings)
        {
            switch (kind)
            {
                case ConnectionErrorKind.AuthFailed:
                    return "Authentication failed for role \"" + settings.Role + "\" on " + settings.Host + ":" + settings.Port + ". Check the role password in the environment.";
                case ConnectionErrorKind.DbUnavailable:
                    return "Cannot reach PostgreSQL at " + settings.Host + ":" + settings.Port + ". Check that the service is running and the port is right.";
                default:
                    var postgres = failure as PostgresException;
                    var code = postgres != null ? postgres.SqlState : "0x" + failure.HResult.ToString("X8");
                    var text = postgres != null ? postgres.MessageText : failure.Message;
                    return "Database error " + code + ": " + Redact(text, settings.Password).TrimEnd('.') + ".";
            }
        }
    }
}
