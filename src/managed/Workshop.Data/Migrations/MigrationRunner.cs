using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using Npgsql;

namespace Workshop.Data.Migrations
{
    /// <summary>Applies a migration set to one database.</summary>
    public sealed class MigrationRunner
    {
        /// <summary>The company schema version this build works with. Mirrored in SchemaVersion.h.</summary>
        public const int SupportedSchemaVersion = 3;

        /// <summary>
        /// Applies the pending migrations, one transaction each, and returns their versions. The connection must be
        /// open with no transaction and stays the caller's.
        /// </summary>
        public IReadOnlyList<int> Run(NpgsqlConnection connection, MigrationSet set)
        {
            if (connection == null)
            {
                throw new ArgumentNullException(nameof(connection));
            }

            if (set == null)
            {
                throw new ArgumentNullException(nameof(set));
            }

            HashSet<int> recorded;
            using (var transaction = Begin(connection))
            {
                recorded = CheckHistory(connection, set);
                transaction.Commit();
            }

            var applied = new List<int>();
            foreach (var migration in set.Migrations.Where(m => !recorded.Contains(m.Version)))
            {
                if (Apply(connection, set, migration))
                {
                    applied.Add(migration.Version);
                }
            }

            return applied;
        }

        // Read committed, so the history read after the lock sees what another runner committed.
        private static NpgsqlTransaction Begin(NpgsqlConnection connection)
        {
            return connection.BeginTransaction(IsolationLevel.ReadCommitted);
        }

        private static bool Apply(NpgsqlConnection connection, MigrationSet set, Migration migration)
        {
            try
            {
                using (var transaction = Begin(connection))
                {
                    if (CheckHistory(connection, set).Contains(migration.Version))
                    {
                        return false;
                    }

                    Execute(connection, "CREATE TABLE IF NOT EXISTS public.schema_migrations ("
                        + "version integer NOT NULL CONSTRAINT pk_schema_migrations PRIMARY KEY, "
                        + "checksum text NOT NULL, "
                        + "applied_at timestamptz NOT NULL DEFAULT now())");
                    Execute(connection, "SET LOCAL search_path = public");
                    Execute(connection, migration.Sql);
                    using (var command = new NpgsqlCommand("INSERT INTO public.schema_migrations (version, checksum) VALUES (@version, @checksum)", connection))
                    {
                        command.Parameters.AddWithValue("version", migration.Version);
                        command.Parameters.AddWithValue("checksum", migration.Checksum);
                        command.ExecuteNonQuery();
                    }

                    transaction.Commit();
                    return true;
                }
            }
            catch (PostgresException failure)
            {
                throw Failure(MigrationFailure.StepFailed, connection, set, migration.Version,
                    "failed and was rolled back: " + failure.MessageText, failure);
            }
        }

        // Takes the runner lock for the current transaction, then refuses before anything changes.
        private static HashSet<int> CheckHistory(NpgsqlConnection connection, MigrationSet set)
        {
            // The two-integer key space cannot collide with the bigint key of the company access lease.
            Execute(connection, "SELECT pg_advisory_xact_lock(1465074993, 1)");

            var history = ReadHistory(connection);
            foreach (var version in history.Keys)
            {
                if (set.Migrations.All(m => m.Version != version))
                {
                    throw Failure(MigrationFailure.UnknownVersion, connection, set, version, "is recorded but not known to this application.");
                }
            }

            foreach (var migration in set.Migrations)
            {
                string checksum;
                if (history.TryGetValue(migration.Version, out checksum) && checksum != migration.Checksum)
                {
                    throw Failure(MigrationFailure.ChecksumMismatch, connection, set, migration.Version, "differs from the script that was applied.");
                }
            }

            foreach (var version in history.Keys)
            {
                if (version > 1 && !history.ContainsKey(version - 1))
                {
                    throw Failure(MigrationFailure.MissingVersion, connection, set, version - 1, "is missing from the history.");
                }
            }

            if (history.Count == 0 && HasObjects(connection))
            {
                throw new MigrationException(
                    MigrationFailure.NotEmpty,
                    null,
                    "Database " + connection.Database + ", migration set " + set.Name + ": schema public holds objects but no migration history.");
            }

            return new HashSet<int>(history.Keys);
        }

        private static SortedDictionary<int, string> ReadHistory(NpgsqlConnection connection)
        {
            var history = new SortedDictionary<int, string>();
            // A query of pg_class, not to_regclass: that answers from the session cache, which the advisory lock does not
            // refresh, so a runner that waited would miss the table the other one just created.
            const string find = "SELECT EXISTS (SELECT 1 FROM pg_catalog.pg_class "
                + "WHERE relnamespace = 'public'::regnamespace AND relname = 'schema_migrations')";
            using (var exists = new NpgsqlCommand(find, connection))
            {
                if (!(bool)exists.ExecuteScalar())
                {
                    return history;
                }
            }

            using (var command = new NpgsqlCommand("SELECT version, checksum FROM public.schema_migrations", connection))
            using (var reader = command.ExecuteReader())
            {
                while (reader.Read())
                {
                    history.Add(reader.GetInt32(0), reader.GetString(1));
                }
            }

            return history;
        }

        private static bool HasObjects(NpgsqlConnection connection)
        {
            const string sql =
                "SELECT EXISTS (SELECT 1 FROM pg_catalog.pg_class WHERE relnamespace = 'public'::regnamespace "
                + "AND relkind IN ('r', 'p', 'v', 'm', 'S', 'f') AND relname NOT IN ('schema_migrations', 'company_creator_record')) "
                + "OR EXISTS (SELECT 1 FROM pg_catalog.pg_proc WHERE pronamespace = 'public'::regnamespace)";
            using (var command = new NpgsqlCommand(sql, connection))
            {
                return (bool)command.ExecuteScalar();
            }
        }

        private static void Execute(NpgsqlConnection connection, string sql)
        {
            using (var command = new NpgsqlCommand(sql, connection))
            {
                command.ExecuteNonQuery();
            }
        }

        private static MigrationException Failure(
            MigrationFailure failure, NpgsqlConnection connection, MigrationSet set, int version, string reason, Exception inner = null)
        {
            return new MigrationException(
                failure,
                version,
                "Database " + connection.Database + ", migration set " + set.Name + ": version " + version + " " + reason,
                inner);
        }
    }
}
