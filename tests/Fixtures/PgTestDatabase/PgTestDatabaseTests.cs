using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Npgsql;
using NUnit.Framework;
using Workshop.Data.Connections;
using Workshop.Data.Tests.Proof;

namespace Workshop.Data.Tests.Fixtures
{
    [TestFixture]
    [Category("Integration")]
    [NonParallelizable]
    public class PgTestDatabaseTests
    {
        [Test]
        [Description("US5-AC1")]
        public void Create_ThenDispose_DatabaseExistsWithGuidNameThenIsGone()
        {
            var prefix = Environment.GetEnvironmentVariable("WSA_TEST_DB_PREFIX") ?? "wsa_test_";
            DatabaseName name;
            using (var database = PgTestDatabase.Create(ProofEnvironment.Provisioner()))
            {
                name = database.Name;
                Assert.That(name.Value, Does.Match("^" + Regex.Escape(prefix) + "[0-9a-f]{8}$"));
                Assert.That(Exists(name), Is.True);

                // An open session must not block the drop.
                using (NpgsqlConnectionFactory.Open(ProofEnvironment.Provisioner(), name))
                {
                    database.Dispose();
                    Assert.That(Exists(name), Is.False);
                }
            }

            Assert.That(Exists(name), Is.False);
        }

        [Test]
        [Description("US5-AC2")]
        public void Drop_PostgresAndWsaCatalogWsa05_IsRefusedAndBothStillExist()
        {
            var protectedNames = new[] { "postgres", "wsa_catalog_wsa05" };
            AssertPolicyRefuses(protectedNames);

            // The catalog is only a refusal target: created when absent and never dropped.
            var catalog = DatabaseName.Create("wsa_catalog_wsa05");
            if (!Exists(catalog))
            {
                Execute(DbStatements.CreateDatabase(catalog));
            }

            foreach (var protectedName in protectedNames)
            {
                var name = DatabaseName.Create(protectedName);
                var refusal = Assert.Throws<DropRefusedException>(() => PgTestDatabase.Drop(ProofEnvironment.Provisioner(), name));
                Assert.That(refusal.Message, Does.Contain("wsa_test_").And.Contain("wsa_c_"));
                Assert.That(Exists(name), Is.True, protectedName + " must still exist");
            }
        }

        [Test]
        [Description("US5-AC3")]
        public void Drop_WsaCAlderTest1_DropsDatabase()
        {
            AssertPolicyRefuses("postgres", "wsa_catalog_wsa05", "wsa_proof");

            var name = DatabaseName.Create("wsa_c_alder_test1_" + Guid.NewGuid().ToString("N").Substring(0, 8));
            Assert.That(Exists(name), Is.False, name + " already exists; this run did not create it, so it is left alone");
            Execute(DbStatements.CreateDatabase(name));
            try
            {
                Assert.That(Exists(name), Is.True);
                PgTestDatabase.Drop(ProofEnvironment.Provisioner(), name);
                Assert.That(Exists(name), Is.False);
            }
            finally
            {
                if (Exists(name))
                {
                    PgTestDatabase.Drop(ProofEnvironment.Provisioner(), name);
                }
            }
        }

        [Test]
        [Description("US5-AC5")]
        public void Create_TwoFeaturePrefixesConcurrently_EachDropsOnlyOwnDatabases()
        {
            // Both prefixes sit inside this feature's prefix, so the run never touches another feature's names.
            const string prefixA = "wsa_test_wsa05_a_";
            const string prefixB = "wsa_test_wsa05_b_";
            var first = Task.Run(() => PgTestDatabase.Create(ProofEnvironment.Provisioner(), prefixA));
            var second = Task.Run(() => PgTestDatabase.Create(ProofEnvironment.Provisioner(), prefixB));
            try
            {
                Task.WaitAll(first, second);
                var a = first.Result;
                var b = second.Result;

                Assert.That(ListByPrefix(prefixA), Does.Contain(a.Name.Value).And.Not.Contain(b.Name.Value));
                Assert.That(ListByPrefix(prefixB), Does.Contain(b.Name.Value).And.Not.Contain(a.Name.Value));
                a.Dispose();
                Assert.That(Exists(a.Name), Is.False);
                Assert.That(Exists(b.Name), Is.True, "dropping one feature's database must leave the other");
                b.Dispose();
                Assert.That(Exists(b.Name), Is.False);
            }
            finally
            {
                foreach (var task in new[] { first, second })
                {
                    if (task.Status == TaskStatus.RanToCompletion)
                    {
                        task.Result.Dispose();
                    }
                }
            }
        }

        // Stops a test before any destructive step when the pure policy would let a protected name through.
        private static void AssertPolicyRefuses(params string[] names)
        {
            foreach (var name in names)
            {
                Assert.That(DropPolicy.IsDroppable(name), Is.False, "RED: " + name + " must be refused before any drop is attempted");
            }
        }

        private static NpgsqlConnection OpenMaintenance()
        {
            return NpgsqlConnectionFactory.Open(ProofEnvironment.Provisioner(), DatabaseName.Create("postgres"));
        }

        private static bool Exists(DatabaseName name)
        {
            using (var connection = OpenMaintenance())
            using (var command = new NpgsqlCommand("select 1 from pg_database where datname = @name", connection))
            {
                command.Parameters.AddWithValue("name", name.Value);
                return command.ExecuteScalar() != null;
            }
        }

        private static List<string> ListByPrefix(string prefix)
        {
            using (var connection = OpenMaintenance())
            using (var command = new NpgsqlCommand("select datname from pg_database where starts_with(datname, @prefix) order by datname", connection))
            {
                command.Parameters.AddWithValue("prefix", prefix);
                using (var reader = command.ExecuteReader())
                {
                    var names = new List<string>();
                    while (reader.Read())
                    {
                        names.Add(reader.GetString(0));
                    }

                    return names;
                }
            }
        }

        private static void Execute(string statement)
        {
            using (var connection = OpenMaintenance())
            using (var command = new NpgsqlCommand(statement, connection))
            {
                command.ExecuteNonQuery();
            }
        }
    }
}
