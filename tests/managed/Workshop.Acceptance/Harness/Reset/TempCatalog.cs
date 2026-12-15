using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Workshop.Acceptance.Harness
{
    /// <summary>One row of the <c>company</c> table.</summary>
    internal sealed class CatalogEntry
    {
        internal CatalogEntry(string code, string databaseName, string status)
        {
            Code = code;
            DatabaseName = databaseName;
            Status = status;
        }

        internal string Code { get; }

        internal string DatabaseName { get; }

        internal string Status { get; }
    }

    /// <summary>A throw-away catalog and the fixture databases of one check; both are dropped on dispose.</summary>
    internal sealed class TempCatalog : IDisposable
    {
        private const string TestPattern = "wsa_test_";
        private const string CompanyPattern = "wsa_c_";

        private readonly List<string> _created = new List<string>();
        private int _entries;

        private TempCatalog()
        {
            Name = NewTestDatabaseName("cat");
        }

        /// <summary>The catalog database name.</summary>
        internal string Name { get; }

        /// <summary>The client of the role that creates and drops the databases.</summary>
        internal PsqlClient Client { get; } = new PsqlClient();

        /// <summary>A catalog name with no database behind it.</summary>
        internal static TempCatalog WithoutDatabase()
        {
            return new TempCatalog();
        }

        /// <summary>A catalog database without the <c>company</c> table.</summary>
        internal static TempCatalog WithoutCompanyTable()
        {
            return Build(catalog => catalog.CreateDatabase(catalog.Name));
        }

        /// <summary>A catalog database with the version 1 schema.</summary>
        internal static TempCatalog Create()
        {
            return Build(catalog =>
            {
                catalog.CreateDatabase(catalog.Name);
                ApplySchema(catalog.Client, catalog.Name);
            });
        }

        internal static string NewTestDatabaseName(string label)
        {
            return TestPrefix() + label + "_" + Suffix();
        }

        internal static string NewCompanyDatabaseName(string label)
        {
            return CompanyPattern + FeatureKey() + "_" + label + "_" + Suffix();
        }

        internal static void ApplySchema(PsqlClient client, string database)
        {
            string script = Path.Combine(PsqlClient.FindRepositoryRoot(), "db", "catalog", "V001__catalog.sql");
            client.Run(database, File.ReadAllText(script));
        }

        /// <summary>Creates a database that is dropped with this catalog.</summary>
        internal void CreateDatabase(string name)
        {
            bool owned = name.StartsWith(TestPrefix(), StringComparison.Ordinal)
                || name.StartsWith(CompanyPattern + FeatureKey() + "_", StringComparison.Ordinal);
            if (!owned || !Regex.IsMatch(name, @"^[a-z0-9_]{1,63}\z"))
            {
                throw new ArgumentException("Not a fixture database name of this run: " + name, nameof(name));
            }
            Client.Run("postgres", "CREATE DATABASE :\"name\";", new Dictionary<string, string> { { "name", name } });
            _created.Add(name);
        }

        /// <summary>Lists a database in this catalog and returns the code of the new entry.</summary>
        internal string AddEntry(string databaseName, string status = "ready")
        {
            string code = _entries == 0 ? "ALDER" : _entries == 1 ? "BIRCH" : "EXTRA" + (_entries - 1);
            InsertEntry(Client, Name, code, databaseName, status);
            _entries++;
            return code;
        }

        internal static void InsertEntry(PsqlClient client, string catalog, string code, string databaseName, string status)
        {
            const string sql = "INSERT INTO company (company_id, code, display_name, database_name, status, first_posting_date) "
                + "VALUES (:'company_id', :'code', :'display_name', :'database_name', :'status', DATE '2026-01-01');";
            client.Run(catalog, sql, new Dictionary<string, string>
            {
                { "company_id", Guid.NewGuid().ToString("D") },
                { "code", code },
                { "display_name", code + " training company" },
                { "database_name", databaseName },
                { "status", status },
            });
        }

        internal IReadOnlyList<CatalogEntry> Entries()
        {
            return ReadEntries(Client, Name);
        }

        /// <summary>The entries of a catalog ordered by code; values are read hex-encoded so that none can split a row.</summary>
        internal static IReadOnlyList<CatalogEntry> ReadEntries(PsqlClient client, string catalog)
        {
            const string sql = "SELECT encode(convert_to(code, 'UTF8'), 'hex') || ' ' "
                + "|| encode(convert_to(database_name, 'UTF8'), 'hex') || ' ' "
                + "|| encode(convert_to(status, 'UTF8'), 'hex') FROM company ORDER BY code, company_id;";
            return client.Run(catalog, sql)
                .Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(row => row.Split(' ').Select(FromHex).ToArray())
                .Select(values => new CatalogEntry(values[0], values[1], values[2]))
                .ToList();
        }

        public void Dispose()
        {
            var failures = new List<string>();
            foreach (string name in Enumerable.Reverse(_created).ToList())
            {
                try
                {
                    DropWithRetry(name);
                    _created.Remove(name);
                }
                catch (HarnessException exception)
                {
                    failures.Add(name + ": " + exception.Message);
                }
            }
            if (failures.Count > 0)
            {
                throw new HarnessException("Teardown could not drop " + string.Join("; ", failures));
            }
        }

        // A session of another role that has just disconnected can still be listed while its backend exits; the provisioner may not
        // terminate it, so the drop is repeated for a few seconds until that backend is gone.
        private void DropWithRetry(string name)
        {
            for (int attempt = 1; ; attempt++)
            {
                try
                {
                    Client.Run("postgres", "DROP DATABASE IF EXISTS :\"name\" WITH (FORCE);",
                        new Dictionary<string, string> { { "name", name } });
                    return;
                }
                catch (HarnessException exception)
                {
                    if (attempt >= 10 || exception.Message.IndexOf("permission denied to terminate process", StringComparison.Ordinal) < 0)
                    {
                        throw;
                    }
                    System.Threading.Thread.Sleep(500);
                }
            }
        }

        private static TempCatalog Build(Action<TempCatalog> steps)
        {
            var catalog = new TempCatalog();
            try
            {
                steps(catalog);
                return catalog;
            }
            catch
            {
                catalog.Dispose();
                throw;
            }
        }

        private static string TestPrefix()
        {
            string prefix = Environment.GetEnvironmentVariable("WSA_TEST_DB_PREFIX");
            if (string.IsNullOrEmpty(prefix))
            {
                return TestPattern;
            }
            if (!prefix.StartsWith(TestPattern, StringComparison.Ordinal))
            {
                throw new HarnessException("WSA_TEST_DB_PREFIX must start with " + TestPattern + ".");
            }
            return prefix;
        }

        private static string FeatureKey()
        {
            string key = TestPrefix().Substring(TestPattern.Length).Trim('_');
            return key.Length == 0 ? "local" : key;
        }

        private static string Suffix()
        {
            return Guid.NewGuid().ToString("N").Substring(0, 8);
        }

        private static string FromHex(string hex)
        {
            var bytes = new byte[hex.Length / 2];
            for (int i = 0; i < bytes.Length; i++)
            {
                bytes[i] = Convert.ToByte(hex.Substring(i * 2, 2), 16);
            }
            return Encoding.UTF8.GetString(bytes);
        }
    }
}
