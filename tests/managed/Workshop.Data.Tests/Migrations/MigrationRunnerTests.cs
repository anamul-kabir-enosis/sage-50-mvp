using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Npgsql;
using NUnit.Framework;
using Workshop.Data.Migrations;
using Workshop.Data.Tests.Migrations.Support;

namespace Workshop.Data.Tests.Migrations
{
    [TestFixture]
    [Category("Integration")]
    public class MigrationRunnerTests
    {
        private const string History = "SELECT version || ' ' || checksum FROM schema_migrations ORDER BY version";
        private const string StarterAccounts = "SELECT account_code || '|' || name || '|' || account_type FROM account ORDER BY account_code";

        private static readonly string[] ExpectedAccounts =
        {
            "1100|Trade Receivables|asset",
            "1300|Stock on Hand|asset",
            "3900|Opening Balance Equity|equity",
            "4000|Product Sales|income",
            "5000|Cost of Goods Sold|expense"
        };

        [Test]
        [Description("US1-AC1")]
        public void Migration_EmptyDatabases_ReachCurrentVersionWithStarterChart()
        {
            using (var catalog = MigratedDatabase.Empty())
            using (var company = MigratedDatabase.Empty())
            {
                Assert.That(Run(catalog, MigrationSet.Catalog), Is.EqualTo(new[] { 1, 2 }));
                Assert.That(Run(company, MigrationSet.Company), Is.EqualTo(new[] { 1, 2, 3 }));

                AssertRecorded(catalog, MigrationSet.Catalog);
                AssertRecorded(company, MigrationSet.Company);
                Assert.That(company.Rows(StarterAccounts), Is.EqualTo(ExpectedAccounts));
                Assert.That(
                    company.Rows("SELECT m.role || '|' || a.account_code FROM account_mapping m JOIN account a USING (account_id) ORDER BY m.role COLLATE \"C\""),
                    Is.EqualTo(new[] { "AR|1100", "COGS|5000", "INVENTORY|1300", "OPENING_BALANCE|3900", "SALES|4000" }));
            }
        }

        [Test]
        [Description("US1-AC2")]
        public void Migration_SecondRun_ChangesNothing()
        {
            using (var company = MigratedDatabase.Company())
            {
                var before = company.Snapshot();

                Assert.That(Run(company, MigrationSet.Company), Is.Empty);
                Assert.That(company.Snapshot(), Is.EqualTo(before));
            }
        }

        [Test]
        [Description("US1-AC3")]
        public void Migration_AlteredChecksum_IsRefused()
        {
            using (var company = MigratedDatabase.Company())
            {
                company.Execute("UPDATE schema_migrations SET checksum = repeat('0', 64) WHERE version = 2");

                AssertRefused(company, MigrationSet.Company, MigrationFailure.ChecksumMismatch, 2);
            }
        }

        [Test]
        [Description("US1-AC4")]
        public void Migration_StepFailsPartWay_LeavesNothingOfThatStep()
        {
            using (var database = MigratedDatabase.Empty())
            {
                var set = Set(
                    "CREATE TABLE kept (id integer);",
                    "CREATE TABLE half (id integer);\nSELECT * FROM no_such_table;");

                var failure = Assert.Throws<MigrationException>(() => Run(database, set));

                Assert.That(failure.Failure, Is.EqualTo(MigrationFailure.StepFailed));
                Assert.That(failure.Version, Is.EqualTo(2));
                Assert.That(failure.InnerException, Is.InstanceOf<PostgresException>());
                Assert.That(failure.Message, Does.Contain(database.Name).And.Contain("test").And.Contain("version 2"));
                Assert.That(database.Rows("SELECT to_regclass('public.half') IS NULL"), Is.EqualTo(new[] { "True" }));
                Assert.That(database.Rows("SELECT to_regclass('public.kept') IS NULL"), Is.EqualTo(new[] { "False" }));
                Assert.That(database.Rows("SELECT version FROM schema_migrations"), Is.EqualTo(new[] { "1" }));
            }
        }

        [Test]
        [Description("US1-AC5")]
        public void Migration_NewerDatabase_IsRefused()
        {
            using (var company = MigratedDatabase.Empty())
            {
                var next = MigrationSet.Company.Migrations.Count + 1;
                var newer = new MigrationSet(
                    "company",
                    MigrationSet.Company.Migrations.Concat(new[] { new Migration(next, "newer", "CREATE TABLE newer_thing (id integer);") }));
                Run(company, newer);

                AssertRefused(company, MigrationSet.Company, MigrationFailure.UnknownVersion, next);
            }
        }

        [Test]
        [Description("US1-AC7")]
        public void Migration_CrlfTextOverLfHistory_AppliesNothing()
        {
            using (var company = MigratedDatabase.Company())
            {
                var crlf = new MigrationSet(
                    "company",
                    MigrationSet.Company.Migrations.Select(m => new Migration(m.Version, m.Name, m.Sql.Replace("\n", "\r\n"))));
                var before = company.Rows(History);

                Assert.That(Run(company, crlf), Is.Empty);
                Assert.That(company.Rows(History), Is.EqualTo(before));
            }
        }

        [Test]
        [Description("US1-AC9")]
        public void Migration_RerunAfterFailure_AppliesOnlyPendingVersions()
        {
            using (var company = MigratedDatabase.Empty())
            {
                var broken = new MigrationSet(
                    "company",
                    new[] { MigrationSet.Company.Migrations[0], new Migration(2, "broken", "SELECT * FROM no_such_table;") });
                Assert.Throws<MigrationException>(() => Run(company, broken));

                Assert.That(Run(company, MigrationSet.Company), Is.EqualTo(new[] { 2, 3 }));
                AssertRecorded(company, MigrationSet.Company);
            }
        }

        [Test]
        [Description("US1-AC11")]
        public void Migration_VersionOneWithCustomer_UpgradesAndKeepsData()
        {
            const string customer = "SELECT row_to_json(c)::text FROM customer c";
            using (var company = MigratedDatabase.Empty())
            {
                Run(company, MigrationSet.Company.UpTo(1));
                company.Execute("INSERT INTO schema_info (version, company_id) VALUES (1, 'c3f6c619-76c0-4ce8-ab6c-80052b2fdd22')");
                company.Execute("INSERT INTO customer (code, name, billing_address, terms_days) VALUES ('C100', 'Finch Studio', '18 Meadow Way', 30)");
                var before = company.Rows(customer);

                Assert.That(Run(company, MigrationSet.Company), Is.EqualTo(new[] { 2, 3 }));
                Assert.That(company.Rows(StarterAccounts), Is.EqualTo(ExpectedAccounts));
                Assert.That(company.Rows(customer), Is.EqualTo(before));
                Assert.That(company.Rows("SELECT version FROM schema_info"), Is.EqualTo(new[] { "3" }));
            }
        }

        [Test]
        public void Migration_GapInHistory_IsRefused()
        {
            using (var company = MigratedDatabase.Company())
            {
                company.Execute("DELETE FROM schema_migrations WHERE version = 1");

                AssertRefused(company, MigrationSet.Company, MigrationFailure.MissingVersion, 1);
            }
        }

        [TestCase("CREATE TABLE stray (id integer)")]
        [TestCase("CREATE VIEW stray AS SELECT 1 AS id")]
        [TestCase("CREATE SEQUENCE stray")]
        [TestCase("CREATE FUNCTION stray() RETURNS integer LANGUAGE sql AS 'SELECT 1'")]
        public void Migration_ObjectsWithoutHistory_IsRefused(string strayObject)
        {
            using (var database = MigratedDatabase.Empty())
            {
                database.Execute(strayObject);

                AssertRefused(database, MigrationSet.Company, MigrationFailure.NotEmpty, null);
            }
        }

        [Test]
        public void MigrationSet_NonContiguousVersions_IsRefused()
        {
            var failure = Assert.Throws<MigrationException>(
                () => new MigrationSet("test", new[] { new Migration(1, "one", "SELECT 1;"), new Migration(3, "three", "SELECT 3;") }));

            Assert.That(failure.Failure, Is.EqualTo(MigrationFailure.MissingVersion));
            Assert.That(failure.Version, Is.EqualTo(2));
        }

        [Test]
        public void Migration_TwoRunnersAtOnce_ApplyEachVersionOnce()
        {
            using (var database = MigratedDatabase.Empty())
            using (var start = new Barrier(2))
            {
                // The sleep keeps the first step open while the second runner arrives.
                var set = Set("SELECT pg_sleep(0.5);\nCREATE TABLE one (id integer);", "CREATE TABLE two (id integer);");
                var runs = new[] { database.Connection, database.Open() }
                    .Select(connection => Task.Factory.StartNew(
                        () =>
                        {
                            start.SignalAndWait(TimeSpan.FromSeconds(30));
                            return new MigrationRunner().Run(connection, set);
                        },
                        TaskCreationOptions.LongRunning))
                    .ToArray();
                Task.WaitAll(runs.Cast<Task>().ToArray());

                Assert.That(runs.SelectMany(run => run.Result), Is.EquivalentTo(new[] { 1, 2 }));
                AssertRecorded(database, set);
            }
        }

        private static MigrationSet Set(params string[] scripts)
        {
            return new MigrationSet("test", scripts.Select((sql, index) => new Migration(index + 1, "step", sql)));
        }

        private static IReadOnlyList<int> Run(MigratedDatabase database, MigrationSet set)
        {
            return new MigrationRunner().Run(database.Connection, set);
        }

        private static void AssertRecorded(MigratedDatabase database, MigrationSet set)
        {
            Assert.That(database.Rows(History), Is.EqualTo(set.Migrations.Select(m => m.Version + " " + m.Checksum)));
            Assert.That(
                database.Rows("SELECT count(*) FROM schema_migrations WHERE applied_at > now() - interval '1 hour'"),
                Is.EqualTo(new[] { set.Migrations.Count.ToString() }));
        }

        private static void AssertRefused(MigratedDatabase database, MigrationSet set, MigrationFailure expected, int? version)
        {
            var before = database.Snapshot();

            var refusal = Assert.Throws<MigrationException>(() => Run(database, set));

            Assert.That(refusal.Failure, Is.EqualTo(expected));
            Assert.That(refusal.Version, Is.EqualTo(version));
            Assert.That(refusal.Message, Does.Contain(database.Name).And.Contain(set.Name));
            if (version.HasValue)
            {
                Assert.That(refusal.Message, Does.Contain("version " + version));
            }

            Assert.That(database.Snapshot(), Is.EqualTo(before));
        }
    }
}
