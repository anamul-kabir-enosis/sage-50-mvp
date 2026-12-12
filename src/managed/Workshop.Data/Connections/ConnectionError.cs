using System;
using System.IO;
using System.Linq;
using System.Net.Sockets;
using System.Text.RegularExpressions;
using Npgsql;

namespace Workshop.Data.Connections
{
    /// <summary>Failure kinds of the managed path. There is no DriverMissing member: Npgsql needs no ODBC driver.</summary>
    public enum ConnectionErrorKind
    {
        DbUnavailable,
        AuthFailed,
        Other
    }

    public sealed class DbConnectionException : Exception
    {
        public DbConnectionException(ConnectionErrorKind kind, string message, string role, string host, int port, Exception inner)
            : base(message, inner)
        {
            Kind = kind;
            Role = role;
            Host = host;
            Port = port;
        }

        public ConnectionErrorKind Kind { get; }

        public string Role { get; }

        public string Host { get; }

        public int Port { get; }
    }

    public static class ConnectionError
    {
        private static readonly Regex PasswordPair = new Regex(@"(?i)(password|pwd)\s*=\s*[^;]*", RegexOptions.Compiled);

        public static ConnectionErrorKind Map(Exception failure)
        {
            for (var current = failure; current != null; current = current.InnerException)
            {
                var postgres = current as PostgresException;
                if (postgres != null)
                {
                    switch (postgres.SqlState)
                    {
                        case "28P01":
                        case "28000":
                            return ConnectionErrorKind.AuthFailed;
                        case "57P03":
                            return ConnectionErrorKind.DbUnavailable;
                        default:
                            return ConnectionErrorKind.Other;
                    }
                }
            }

            if (failure is NpgsqlException && HasTransportCause(failure))
            {
                return ConnectionErrorKind.DbUnavailable;
            }

            return ConnectionErrorKind.Other;
        }

        public static string Redact(string text, params string[] secrets)
        {
            if (text == null)
            {
                return string.Empty;
            }

            var result = PasswordPair.Replace(text, "$1=***");
            if (secrets != null)
            {
                foreach (var secret in secrets)
                {
                    if (!string.IsNullOrEmpty(secret))
                    {
                        result = result.Replace(secret, "***");
                    }
                }
            }

            return result;
        }

        private static bool HasTransportCause(Exception failure)
        {
            for (var current = failure; current != null; current = current.InnerException)
            {
                if (current is SocketException || current is TimeoutException || current is IOException)
                {
                    return true;
                }

                var aggregate = current as AggregateException;
                if (aggregate != null && aggregate.InnerExceptions.Any(HasTransportCause))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
