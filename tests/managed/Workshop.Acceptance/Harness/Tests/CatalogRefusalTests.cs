#if WSA_TEST_HOOKS
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace Workshop.Acceptance.Harness.Tests
{
    /// <summary>
    /// The catalog refusal trigger of provision.catalog_refusal on a temporary catalog. Workshop.Contracts is loaded by reflection from
    /// the output folder because this project does not reference it; the SQL it returns is run through psql.
    /// </summary>
    [TestFixture]
    [Category("Integration")]
    public class CatalogRefusalTests
    {
        private const string TriggerName = "tr_company_wsa_test_refusal";
        private const string Code = "ALDER";

        // The write statements of WSA-08 CatalogSql (41e59d9), with psql variables in place of the @parameters.
        private static readonly string[] WriteNames =
        {
            "ReserveInsert", "ReserveTakeover", "MarkProvisioning", "MarkReady",
            "MarkFailedKeepPointer", "MarkFailedClearPointer", "ClearPointer",
        };

        private static readonly Dictionary<string, WriteCase> Writes = new Dictionary<string, WriteCase>
        {
            {
                "ReserveInsert",
                new WriteCase(
                    null, false,
                    "INSERT INTO company (company_id, code, display_name, database_name, status, first_posting_date, provisioning_operation_id) "
                    + "VALUES (:'company_id', :'code', :'display_name', :'database_name', 'reserved', :'first_posting_date', :'operation_id') "
                    + "ON CONFLICT DO NOTHING",
                    "reserved", true)
            },
            {
                "ReserveTakeover",
                new WriteCase(
                    "failed", false,
                    "UPDATE company SET status = 'reserved', provisioning_operation_id = :'operation_id', display_name = :'display_name', "
                    + "first_posting_date = :'first_posting_date' "
                    + "WHERE company_id = :'company_id' AND status = 'failed' AND provisioning_operation_id IS NULL",
                    "reserved", true)
            },
            {
                "MarkProvisioning",
                new WriteCase(
                    "reserved", true,
                    "UPDATE company SET status = 'provisioning' "
                    + "WHERE company_id = :'company_id' AND provisioning_operation_id = :'operation_id' AND status = 'reserved'",
                    "provisioning", true)
            },
            {
                "MarkReady",
                new WriteCase(
                    "provisioning", true,
                    "UPDATE company SET status = 'ready', schema_version = :'schema_version', provisioning_operation_id = NULL "
                    + "WHERE company_id = :'company_id' AND provisioning_operation_id = :'operation_id' AND status = 'provisioning'",
                    "ready", false)
            },
            {
                "MarkFailedKeepPointer",
                new WriteCase(
                    "provisioning", true,
                    "UPDATE company SET status = 'failed' "
                    + "WHERE company_id = :'company_id' AND provisioning_operation_id = :'operation_id' AND status IN ('reserved', 'provisioning')",
                    "failed", true)
            },
            {
                "MarkFailedClearPointer",
                new WriteCase(
                    "provisioning", true,
                    "UPDATE company SET status = 'failed', provisioning_operation_id = NULL "
                    + "WHERE company_id = :'company_id' AND provisioning_operation_id = :'operation_id' AND status IN ('reserved', 'provisioning')",
                    "failed", false)
            },
            {
                "ClearPointer",
                new WriteCase(
                    "failed", true,
                    "UPDATE company SET provisioning_operation_id = NULL "
                    + "WHERE company_id = :'company_id' AND provisioning_operation_id = :'operation_id' AND status = 'failed'",
                    "failed", false)
            },
        };

        private sealed class WriteCase
        {
            internal WriteCase(string seedStatus, bool seedPointer, string sql, string resultStatus, bool resultPointer)
            {
                SeedStatus = seedStatus;
                SeedPointer = seedPointer;
                Sql = sql;
                ResultStatus = resultStatus;
                ResultPointer = resultPointer;
            }

            internal string SeedStatus { get; }

            internal bool SeedPointer { get; }

            internal string Sql { get; }

            internal string ResultStatus { get; }

            internal bool ResultPointer { get; }
        }

        private sealed class Refusal
        {
            internal string InstallSql;
            internal string RemoveSql;
        }

        private static Refusal Load(string action)
        {
            string path = Path.Combine(AppSession.OutputFolder, "Workshop.Contracts.dll");
            Assert.That(File.Exists(path), Is.True, "RED: Workshop.Contracts.dll is not in the test output folder: " + path);
            Type type = Assembly.LoadFrom(path).GetType("Workshop.Contracts.Testing.CatalogRefusal", false);
            Assert.That(type, Is.Not.Null, "RED: Workshop.Contracts.dll has no CatalogRefusal (a build without WSA_TEST_HOOKS?)");

            object parsed = type.GetMethod("Parse", BindingFlags.Public | BindingFlags.Static).Invoke(null, new object[] { action });
            Assert.That(parsed, Is.Not.Null, "RED: CatalogRefusal.Parse rejected " + action);
            return new Refusal
            {
                InstallSql = (string)type.GetProperty("InstallSql").GetValue(parsed, null),
                RemoveSql = (string)type.GetProperty("RemoveSql").GetValue(parsed, null),
            };
        }

        private static IDictionary<string, string> Variables(string operationId, string companyId)
        {
            return new Dictionary<string, string>
            {
                { "company_id", companyId },
                { "operation_id", operationId },
                { "code", Code },
                { "display_name", "Alder training company" },
                { "database_name", "wsa_c_cc56_alder" },
                { "first_posting_date", "2026-01-01" },
                { "schema_version", "2" },
            };
        }

        private static string State(TempCatalog catalog)
        {
            return catalog.Client.Run(
                catalog.Name,
                "SELECT coalesce(string_agg(status || ' ' || (provisioning_operation_id IS NOT NULL)::text, ';'), 'none') FROM company;");
        }

        private static void Seed(TempCatalog catalog, WriteCase write, string operationId, string companyId)
        {
            catalog.Client.Run(catalog.Name, "DELETE FROM company;");
            if (write.SeedStatus == null)
            {
                return;
            }

            catalog.Client.Run(
                catalog.Name,
                "INSERT INTO company (company_id, code, display_name, database_name, status, first_posting_date, provisioning_operation_id) "
                + "VALUES (:'company_id', :'code', :'display_name', :'database_name', :'status', DATE '2026-01-01', "
                + (write.SeedPointer ? ":'operation_id'" : "NULL") + ");",
                new Dictionary<string, string>(Variables(operationId, companyId)) { { "status", write.SeedStatus } });
        }

        // Runs one write on a freshly seeded row with the trigger of the refusal installed (or none) and reports what happened.
        private static string Attempt(TempCatalog catalog, Refusal refusal, string name, bool install)
        {
            WriteCase write = Writes[name];
            string operationId = Guid.NewGuid().ToString("D");
            string companyId = Guid.NewGuid().ToString("D");
            Seed(catalog, write, operationId, companyId);
            string before = State(catalog);

            if (install)
            {
                catalog.Client.Run(catalog.Name, refusal.InstallSql);
            }

            try
            {
                catalog.Client.Run(catalog.Name, write.Sql, Variables(operationId, companyId));
            }
            catch (HarnessException exception)
            {
                Assert.That(
                    exception.Message, Does.Contain(TriggerName).And.Not.Contain("wsa_reject"),
                    "RED: " + name + " failed, but not with the message of the catalog trigger");
                Assert.That(State(catalog), Is.EqualTo(before), "RED: the refused " + name + " changed the catalog");
                return "refused";
            }
            finally
            {
                if (install)
                {
                    catalog.Client.Run(catalog.Name, refusal.RemoveSql);
                }
            }

            string expected = write.ResultStatus + " " + (write.ResultPointer ? "true" : "false");
            Assert.That(State(catalog), Is.EqualTo(expected), "RED: " + name + " passed but did not make its change");
            return "passed";
        }

        private static void AssertRefused(string action, params string[] refused)
        {
            Refusal refusal = Load(action);
            using (TempCatalog catalog = TempCatalog.Create())
            {
                var outcomes = WriteNames.ToDictionary(name => name, name => Attempt(catalog, refusal, name, true));
                string[] actual = WriteNames.Where(name => outcomes[name] == "refused").ToArray();
                TestContext.Progress.WriteLine(action + ": " + string.Join(", ", WriteNames.Select(name => name + "=" + outcomes[name])));
                Assert.That(actual, Is.EqualTo(refused), "RED: the refused writes of " + action);
            }
        }

        [Test]
        [Description("CC56-AC12")]
        public void Install_BeforeCreateAll_RefusesReserveWritesOnly()
        {
            AssertRefused("refuse:target=all:phase=before_create", "ReserveInsert", "ReserveTakeover");
        }

        [Test]
        [Description("CC56-AC12")]
        public void Install_AfterCreateReady_RefusesMarkReadyOnly()
        {
            AssertRefused("refuse:target=ready:phase=after_create", "MarkReady");
        }

        [Test]
        [Description("CC56-AC12")]
        public void Install_AfterCreateFailed_RefusesTheThreeFailedWrites()
        {
            AssertRefused(
                "refuse:target=failed:phase=after_create", "MarkFailedKeepPointer", "MarkFailedClearPointer", "ClearPointer");
        }

        [Test]
        [Description("CC56-AC12")]
        public void Install_AfterCreateAll_RefusesReadyAndFailedWritesButNotMarkProvisioning()
        {
            AssertRefused(
                "refuse:target=all:phase=after_create",
                "MarkReady", "MarkFailedKeepPointer", "MarkFailedClearPointer", "ClearPointer");
        }

        [Test]
        [Description("CC56-AC12")]
        public void Remove_AfterInstall_EveryWritePasses()
        {
            Refusal refusal = Load("refuse:target=all:phase=after_create");
            Refusal beforeCreate = Load("refuse:target=all:phase=before_create");
            using (TempCatalog catalog = TempCatalog.Create())
            {
                Assert.That(refusal.InstallSql, Is.Not.Empty, "RED: InstallSql is empty");
                Assert.That(refusal.RemoveSql, Is.Not.Empty, "RED: RemoveSql is empty");
                foreach (Refusal installed in new[] { refusal, beforeCreate })
                {
                    catalog.Client.Run(catalog.Name, installed.InstallSql);
                    catalog.Client.Run(catalog.Name, installed.RemoveSql);
                }

                var outcomes = WriteNames.ToDictionary(name => name, name => Attempt(catalog, refusal, name, false));
                Assert.That(outcomes.Values, Is.All.EqualTo("passed"), "RED: a write was refused after the removal");

                string left = catalog.Client.Run(
                    catalog.Name,
                    "SELECT (SELECT count(*) FROM pg_trigger WHERE tgname = 'tr_company_wsa_test_refusal') "
                    + "|| ' ' || (SELECT count(*) FROM pg_proc WHERE proname = 'wsa_test_catalog_refusal');");
                Assert.That(left, Is.EqualTo("0 0"), "RED: the trigger or its function is still in the catalog");
            }
        }

        private const string InstalledCount =
            "SELECT (SELECT count(*) FROM pg_trigger WHERE tgname = 'tr_company_wsa_test_refusal') "
            + "|| ' ' || (SELECT count(*) FROM pg_proc WHERE proname = 'wsa_test_catalog_refusal');";

        [Test]
        [Description("CC56-AC12")]
        public void Install_OnDatabaseOutsideTestNamePattern_RefusesAndInstallsNothing()
        {
            Refusal refusal = Load("refuse:target=all:phase=after_create");
            using (TempCatalog catalog = TempCatalog.Create())
            {
                string name = TempCatalog.NewCompanyDatabaseName("guard");
                catalog.CreateDatabase(name);
                TempCatalog.ApplySchema(catalog.Client, name);

                var failure = Assert.Throws<HarnessException>(
                    () => catalog.Client.Run(name, refusal.InstallSql),
                    "RED: the install ran on a database outside the wsa_test_ pattern");

                Assert.That(failure.Message, Does.Contain("wsa_test_").And.Contain(name), "RED: the error does not name the rule and the database");
                Assert.That(catalog.Client.Run(name, InstalledCount), Is.EqualTo("0 0"), "RED: the refused install left the trigger or its function");
            }
        }

        [Test]
        [Description("CC56-AC12")]
        public void Install_OnTemporaryCatalog_InstallsTriggerAndFunctionAndRunsAgain()
        {
            Refusal refusal = Load("refuse:target=all:phase=before_create");
            using (TempCatalog catalog = TempCatalog.Create())
            {
                catalog.Client.Run(catalog.Name, refusal.InstallSql);
                catalog.Client.Run(catalog.Name, refusal.InstallSql);
                Assert.That(catalog.Client.Run(catalog.Name, InstalledCount), Is.EqualTo("1 1"), "RED: the guard blocked the install on the temporary catalog");
            }
        }

        [Test]
        [Description("CC56-AC16")]
        public void RefusedWrite_Message_NamesTriggerAndCarriesRemovalHint()
        {
            Refusal refusal = Load("refuse:target=all:phase=before_create");
            using (TempCatalog catalog = TempCatalog.Create())
            {
                catalog.Client.Run(catalog.Name, refusal.InstallSql);
                var failure = Assert.Throws<HarnessException>(
                    () => catalog.Client.Run(catalog.Name, Writes["ReserveInsert"].Sql, Variables(Guid.NewGuid().ToString("D"), Guid.NewGuid().ToString("D"))),
                    "RED: the write was not refused");

                Assert.That(failure.Message, Does.Contain(TriggerName).And.Not.Contain("wsa_reject"), "RED: the message does not name the catalog trigger");
                Assert.That(
                    failure.Message,
                    Does.Contain("DROP TRIGGER IF EXISTS " + TriggerName).And.Contain("DROP FUNCTION IF EXISTS wsa_test_catalog_refusal"),
                    "RED: the message has no removal hint");
            }
        }

        [Test]
        [Description("CC56-AC16")]
        public void DocumentedRemovalSql_AfterInstall_RemovesTriggerAndFunction()
        {
            Refusal refusal = Load("refuse:target=all:phase=after_create");
            string guide = File.ReadAllText(Path.Combine(PsqlClient.FindRepositoryRoot(), "docs", "testing.md"));
            Match block = Regex.Match(
                guide, @"```sql\r?\n(?<sql>(?:(?!```).)*?DROP TRIGGER IF EXISTS tr_company_wsa_test_refusal(?:(?!```).)*?)```", RegexOptions.Singleline);
            Assert.That(block.Success, Is.True, "RED: docs/testing.md has no sql block with the removal statements");

            using (TempCatalog catalog = TempCatalog.Create())
            {
                catalog.Client.Run(catalog.Name, refusal.InstallSql);
                Assert.That(catalog.Client.Run(catalog.Name, InstalledCount), Is.EqualTo("1 1"), "the install did not create the trigger");

                catalog.Client.Run(catalog.Name, block.Groups["sql"].Value);
                Assert.That(catalog.Client.Run(catalog.Name, InstalledCount), Is.EqualTo("0 0"), "RED: the documented SQL left the trigger or its function");
                catalog.Client.Run(catalog.Name, block.Groups["sql"].Value);
            }
        }
    }
}
#endif
