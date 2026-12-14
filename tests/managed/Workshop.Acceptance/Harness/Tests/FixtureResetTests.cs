using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;

namespace Workshop.Acceptance.Harness.Tests
{
    /// <summary>The fixture reset over temporary catalogs; every check passes its own catalog to the reset.</summary>
    [TestFixture]
    [Category("Integration")]
    public class FixtureResetTests
    {
        private const string ForeignDatabase = "customer_data";

        private static string Company(TempCatalog catalog, string label)
        {
            string name = TempCatalog.NewCompanyDatabaseName(label);
            catalog.CreateDatabase(name);
            return name;
        }

        private static string Unlisted(TempCatalog catalog, string label)
        {
            string name = TempCatalog.NewTestDatabaseName(label);
            catalog.CreateDatabase(name);
            return name;
        }

        private static ResetResult Report(string label, ResetResult result)
        {
            TestContext.Progress.WriteLine(label + ": exit " + result.ExitCode + Environment.NewLine + result.Output);
            return result;
        }

        private static string[] Listed(TempCatalog catalog)
        {
            return catalog.Entries().Select(entry => entry.DatabaseName).ToArray();
        }

        private static string[] Names(IReadOnlyList<ResetProblem> problems)
        {
            return problems.Select(problem => problem.Database).ToArray();
        }

        [Test]
        [Description("US3-AC1")]
        public void Preview_ListedAndForeignDatabases_ListsAndRefusesWithoutChange()
        {
            using (var catalog = TempCatalog.Create())
            {
                string alder = Company(catalog, "alder");
                string birch = Unlisted(catalog, "birch");
                string orphan = Unlisted(catalog, "orphan");
                catalog.AddEntry(alder);
                catalog.AddEntry(birch);
                catalog.AddEntry(ForeignDatabase);
                TestContext.Progress.WriteLine("US3-AC1: databases created and catalog migrated by " + PsqlClient.ProvisionerRole);

                var result = Report("US3-AC1 preview", new FixtureReset(catalog.Name).Preview());

                Assert.That(result.ExitCode, Is.EqualTo(0), result.Output);
                Assert.That(result.Catalog, Is.EqualTo(catalog.Name), result.Output);
                Assert.That(result.WouldRemove, Is.EquivalentTo(new[] { alder, birch }), result.Output);
                Assert.That(Names(result.Refused), Is.EqualTo(new[] { ForeignDatabase }), result.Output);
                Assert.That(result.Removed, Is.Empty, result.Output);
                Assert.That(Listed(catalog), Is.EquivalentTo(new[] { alder, birch, ForeignDatabase }));
                foreach (string name in new[] { alder, birch, orphan })
                {
                    Assert.That(catalog.Client.DatabaseExists(name), Is.True, name);
                }
            }
        }

        [Test]
        [Description("US3-AC2")]
        public void Reset_ListedFixture_RemovesDatabaseAndEntryAndKeepsCatalog()
        {
            using (var catalog = TempCatalog.Create())
            {
                string alder = Company(catalog, "alder");
                catalog.AddEntry(alder);
                TestContext.Progress.WriteLine("US3-AC2: databases created and catalog migrated by " + PsqlClient.ProvisionerRole);

                var result = Report("US3-AC2 reset", new FixtureReset(catalog.Name).Reset());

                Assert.That(result.ExitCode, Is.EqualTo(0), result.Output);
                Assert.That(result.Catalog, Is.EqualTo(catalog.Name), result.Output);
                Assert.That(result.Removed, Is.EqualTo(new[] { alder }), result.Output);
                Assert.That(Listed(catalog), Is.Empty);
                Assert.That(catalog.Client.DatabaseExists(alder), Is.False);
                Assert.That(catalog.Client.DatabaseExists(catalog.Name), Is.True);
            }
        }

        [Test]
        [Description("US3-AC5")]
        public void Reset_UnlistedDatabase_IsKept()
        {
            using (var catalog = TempCatalog.Create())
            {
                string orphan = Unlisted(catalog, "orphan");

                var result = new FixtureReset(catalog.Name).Reset();

                Assert.That(result.ExitCode, Is.EqualTo(0), result.Output);
                Assert.That(result.Output, Does.Contain("WSA-RESET\tNOTHING"));
                Assert.That(catalog.Client.DatabaseExists(orphan), Is.True);
            }
        }

        [Test]
        [Description("US3-AC6")]
        public void Reset_EntryWithoutDatabase_IsCleared()
        {
            using (var catalog = TempCatalog.Create())
            {
                string missing = TempCatalog.NewCompanyDatabaseName("alder");
                catalog.AddEntry(missing, "provisioning");

                var result = new FixtureReset(catalog.Name).Reset();

                Assert.That(result.ExitCode, Is.EqualTo(0), result.Output);
                Assert.That(result.Removed, Is.EqualTo(new[] { missing }), result.Output);
                Assert.That(Listed(catalog), Is.Empty);
            }
        }

        [Test]
        [Description("US3-AC10")]
        public void Preview_NoCatalogDatabase_ReportsNothingAndCreatesNothing()
        {
            using (var catalog = TempCatalog.WithoutDatabase())
            {
                var result = new FixtureReset(catalog.Name).Preview();

                Assert.That(result.ExitCode, Is.EqualTo(0), result.Output);
                Assert.That(result.Output, Does.Contain("WSA-RESET\tNOTHING").And.Contain(catalog.Name));
                Assert.That(catalog.Client.DatabaseExists(catalog.Name), Is.False);
            }
        }

        [Test]
        [Description("US3-AC11")]
        public void Reset_CatalogWithoutCompanyTable_ReportsNothingAndChangesNothing()
        {
            using (var catalog = TempCatalog.WithoutCompanyTable())
            {
                var result = new FixtureReset(catalog.Name).Reset();

                Assert.That(result.ExitCode, Is.EqualTo(0), result.Output);
                Assert.That(result.Output, Does.Contain("WSA-RESET\tNOTHING").And.Contain(catalog.Name));
                Assert.That(catalog.Client.Run(catalog.Name, "SELECT to_regclass('public.company') IS NULL;"),
                    Is.EqualTo("t"));
            }
        }

        [Test]
        [Description("US3-AC12")]
        public void Reset_LimitedToOneDatabase_RemovesOnlyThatOne()
        {
            using (var catalog = TempCatalog.Create())
            {
                string alder = Company(catalog, "alder");
                string birch = Unlisted(catalog, "birch");
                catalog.AddEntry(alder);
                catalog.AddEntry(birch);

                var result = new FixtureReset(catalog.Name).Reset(alder);

                Assert.That(result.ExitCode, Is.EqualTo(0), result.Output);
                Assert.That(result.Removed, Is.EqualTo(new[] { alder }), result.Output);
                Assert.That(Listed(catalog), Is.EqualTo(new[] { birch }));
                Assert.That(catalog.Client.DatabaseExists(alder), Is.False);
                Assert.That(catalog.Client.DatabaseExists(birch), Is.True);
            }
        }

        [TestCase(null)]
        [TestCase("")]
        [Description("US3-AC1")]
        public void Constructor_NullOrEmptyCatalog_ThrowsArgumentException(string catalog)
        {
            Assert.Throws<ArgumentException>(() => new FixtureReset(catalog));
        }

        [Test]
        [Description("US3-AC1")]
        public void Preview_CatalogInEnvironmentDiffers_UsesTheCatalogArgument()
        {
            string argument = TempCatalog.NewTestDatabaseName("cat");
            string decoy = TempCatalog.NewTestDatabaseName("decoy");

            var passed = new Dictionary<string, string> { { "WSA_CATALOG_DB", decoy } };
            var result = new FixtureReset(argument, passed).Preview();
            Assert.That(result.Catalog, Is.EqualTo(argument), result.Output);

            string before = Environment.GetEnvironmentVariable("WSA_CATALOG_DB");
            try
            {
                Environment.SetEnvironmentVariable("WSA_CATALOG_DB", decoy);
                result = new FixtureReset(argument).Preview();
                Assert.That(result.Catalog, Is.EqualTo(argument), result.Output);
            }
            finally
            {
                Environment.SetEnvironmentVariable("WSA_CATALOG_DB", before);
            }
        }

        [Test]
        [Description("US3-AC3")]
        public void Reset_LimitedToServerDatabase_IsRefused()
        {
            using (var catalog = TempCatalog.Create())
            {
                string alder = Company(catalog, "alder");
                catalog.AddEntry(alder);

                var result = new FixtureReset(catalog.Name).Reset("postgres");

                Assert.That(result.ExitCode, Is.EqualTo(1), result.Output);
                Assert.That(Names(result.Refused), Is.EqualTo(new[] { "postgres" }), result.Output);
                Assert.That(result.Removed, Is.Empty, result.Output);
                Assert.That(catalog.Client.DatabaseExists("postgres"), Is.True);
                Assert.That(catalog.Client.DatabaseExists(alder), Is.True);
                Assert.That(Listed(catalog), Is.EqualTo(new[] { alder }));
            }
        }

        [Test]
        [Description("US3-AC4")]
        public void Reset_EntriesOutsideNamingRule_AreLeftAndRunFails()
        {
            using (var catalog = TempCatalog.Create())
            {
                string alder = Company(catalog, "alder");
                catalog.AddEntry(alder);
                catalog.AddEntry(ForeignDatabase);
                catalog.AddEntry("wsa_c_x;drop");

                var result = new FixtureReset(catalog.Name).Reset();

                Assert.That(result.ExitCode, Is.EqualTo(1), result.Output);
                Assert.That(result.Removed, Is.EqualTo(new[] { alder }), result.Output);
                Assert.That(Names(result.Refused), Is.EquivalentTo(new[] { ForeignDatabase, "wsa_c_x;drop" }), result.Output);
                Assert.That(Listed(catalog), Is.EquivalentTo(new[] { ForeignDatabase, "wsa_c_x;drop" }));
                Assert.That(catalog.Client.DatabaseExists(alder), Is.False);
            }
        }

        [Test]
        [Description("US3-AC7")]
        public void Reset_ServerUnreachable_FailsAndChangesNothing()
        {
            using (var catalog = TempCatalog.Create())
            {
                string alder = Company(catalog, "alder");
                catalog.AddEntry(alder);
                var unreachable = new Dictionary<string, string> { { "WSA_PG_HOST", "localhost" }, { "WSA_PG_PORT", "1" } };

                var result = new FixtureReset(catalog.Name, unreachable).Reset();

                Assert.That(result.ExitCode, Is.EqualTo(2), result.Output);
                Assert.That(result.Output, Does.Contain("WSA-RESET\tERROR").And.Contain("localhost:1").And.Contain("Check"));
                Assert.That(result.Removed, Is.Empty, result.Output);
                Assert.That(catalog.Client.DatabaseExists(alder), Is.True);
                Assert.That(Listed(catalog), Is.EqualTo(new[] { alder }));
            }
        }

        [Test]
        [Description("US3-AC8")]
        public void Reset_DatabaseInUse_KeepsItsEntryAndRunFails()
        {
            using (var catalog = TempCatalog.Create())
            {
                string alder = Company(catalog, "alder");
                string birch = Unlisted(catalog, "birch");
                catalog.AddEntry(alder);
                catalog.AddEntry(birch);

                ResetResult result;
                using (catalog.Client.Hold(birch))
                {
                    result = new FixtureReset(catalog.Name).Reset();
                }

                Assert.That(result.ExitCode, Is.EqualTo(1), result.Output);
                Assert.That(result.Removed, Is.EqualTo(new[] { alder }), result.Output);
                Assert.That(Names(result.Failed), Is.EqualTo(new[] { birch }), result.Output);
                Assert.That(result.Failed[0].Reason, Does.Contain("being accessed"));
                Assert.That(Listed(catalog), Is.EqualTo(new[] { birch }));
                Assert.That(catalog.Client.DatabaseExists(birch), Is.True);
            }
        }

        [Test]
        [Description("US3-AC9")]
        public void Reset_RerunAfterFailedDrop_RemovesTheRest()
        {
            using (var catalog = TempCatalog.Create())
            {
                string birch = Unlisted(catalog, "birch");
                catalog.AddEntry(birch);
                var reset = new FixtureReset(catalog.Name);
                using (catalog.Client.Hold(birch))
                {
                    Assert.That(reset.Reset().ExitCode, Is.EqualTo(1));
                }

                var result = reset.Reset();

                Assert.That(result.ExitCode, Is.EqualTo(0), result.Output);
                Assert.That(result.Removed, Is.EqualTo(new[] { birch }), result.Output);
                Assert.That(Listed(catalog), Is.Empty);
                Assert.That(catalog.Client.DatabaseExists(birch), Is.False);
            }
        }

        [Test]
        [Description("US3-AC13")]
        public void Reset_LimitedToUnlistedDatabase_IsRefused()
        {
            using (var catalog = TempCatalog.Create())
            {
                string alder = Company(catalog, "alder");
                string orphan = Unlisted(catalog, "orphan");
                catalog.AddEntry(alder);

                var result = new FixtureReset(catalog.Name).Reset(orphan);

                Assert.That(result.ExitCode, Is.EqualTo(1), result.Output);
                Assert.That(Names(result.Refused), Is.EqualTo(new[] { orphan }), result.Output);
                Assert.That(result.Refused[0].Reason, Is.EqualTo("not listed"));
                Assert.That(catalog.Client.DatabaseExists(alder), Is.True);
                Assert.That(catalog.Client.DatabaseExists(orphan), Is.True);
                Assert.That(Listed(catalog), Is.EqualTo(new[] { alder }));
            }
        }

        [Test]
        [Description("US3-AC14")]
        public void Reset_CatalogListsItself_RefusesItAsTheCatalog()
        {
            using (var catalog = TempCatalog.Create())
            {
                string alder = Company(catalog, "alder");
                catalog.AddEntry(alder);
                catalog.AddEntry(catalog.Name);
                var reset = new FixtureReset(catalog.Name);

                var preview = reset.Preview();
                Assert.That(Names(preview.Refused), Is.EqualTo(new[] { catalog.Name }), preview.Output);

                var result = reset.Reset();

                Assert.That(result.ExitCode, Is.EqualTo(1), result.Output);
                Assert.That(Names(result.Refused), Is.EqualTo(new[] { catalog.Name }), result.Output);
                Assert.That(result.Refused[0].Reason, Is.EqualTo("is the catalog"));
                Assert.That(result.Failed, Is.Empty, result.Output);
                Assert.That(result.Removed, Is.EqualTo(new[] { alder }), result.Output);
                Assert.That(Listed(catalog), Is.EqualTo(new[] { catalog.Name }));
                Assert.That(catalog.Client.DatabaseExists(catalog.Name), Is.True);
            }
        }

        [Test]
        [Description("US3-AC4")]
        public void DropRule_Wsa05Cases_MatchExpected()
        {
            string path = Path.Combine(PsqlClient.FindRepositoryRoot(), "tests", "Fixtures", "DropPolicyCases.txt");
            var cases = File.ReadAllLines(path, Encoding.UTF8)
                .Where(line => line.Length > 0 && !line.StartsWith("#", StringComparison.Ordinal))
                .Select(line => line.Split('\t'))
                .ToList();
            Assert.That(cases, Is.Not.Empty);

            bool[] answers = DropRule(cases.Select(values => values[0]).ToList());

            for (int i = 0; i < cases.Count; i++)
            {
                Assert.That(answers[i], Is.EqualTo(bool.Parse(cases[i][1])), "name \"" + cases[i][0] + "\"");
            }
        }

        [Test]
        [Description("US3-AC4")]
        public void DropRule_NameWithTrailingLineFeed_IsNotDroppable()
        {
            Assert.That(DropRule(new[] { "wsa_test_x", "wsa_test_x\n" }), Is.EqualTo(new[] { true, false }));
        }

        [Test]
        [Description("US3-AC4")]
        public void Reset_DatabaseNameWithLineBreak_IsRefusedAndOtherDatabaseSurvives()
        {
            using (var catalog = TempCatalog.Create())
            {
                string other = Unlisted(catalog, "other");
                string listed = ForeignDatabase + "\n" + other;
                catalog.AddEntry(listed);

                var result = new FixtureReset(catalog.Name).Reset();

                Assert.That(result.ExitCode, Is.EqualTo(1), result.Output);
                Assert.That(Names(result.Refused), Is.EqualTo(new[] { ForeignDatabase + "?" + other }), result.Output);
                Assert.That(result.Removed, Is.Empty, result.Output);
                Assert.That(catalog.Client.DatabaseExists(other), Is.True);
                Assert.That(Listed(catalog), Is.EqualTo(new[] { listed }));
            }
        }

        [Test]
        [Description("US3-AC3")]
        public void Preview_LimitedToRefusedDatabase_PrintsRefusedAndSucceeds()
        {
            using (var catalog = TempCatalog.Create())
            {
                var result = new FixtureReset(catalog.Name).Preview("postgres");

                Assert.That(result.ExitCode, Is.EqualTo(0), result.Output);
                Assert.That(Names(result.Refused), Is.EqualTo(new[] { "postgres" }), result.Output);
            }
        }

        [Test]
        [Description("US3-AC10")]
        public void Run_NoCatalogWithDatabaseLimit_RefusesFailingNameAndReportsNothingForPassingName()
        {
            using (var catalog = TempCatalog.WithoutDatabase())
            {
                var reset = new FixtureReset(catalog.Name);

                var preview = reset.Preview("postgres");
                Assert.That(preview.ExitCode, Is.EqualTo(0), preview.Output);
                Assert.That(Names(preview.Refused), Is.EqualTo(new[] { "postgres" }), preview.Output);

                var refused = reset.Reset("postgres");
                Assert.That(refused.ExitCode, Is.EqualTo(1), refused.Output);
                Assert.That(Names(refused.Refused), Is.EqualTo(new[] { "postgres" }), refused.Output);

                var nothing = reset.Reset(TempCatalog.NewTestDatabaseName("none"));
                Assert.That(nothing.ExitCode, Is.EqualTo(0), nothing.Output);
                Assert.That(nothing.Output, Does.Contain("WSA-RESET\tNOTHING"));
                Assert.That(nothing.Refused, Is.Empty, nothing.Output);
            }
        }

        [Test]
        [Description("US3-AC7")]
        public void RealCatalog_OwnedByAppRoleWithoutGrant_ReportsErrorAndChangesNothing()
        {
            using (var owner = TempCatalog.WithoutDatabase())
            {
                var app = new PsqlClient(PsqlClient.AppRole, PsqlClient.AppPasswordVariable);
                string alder;
                string catalog = AppOwnedCatalog(owner, app, out alder);
                var reset = new FixtureReset(catalog);

                foreach (var result in new[]
                {
                    Report("app-owned catalog, no grant, preview", reset.Preview()),
                    Report("app-owned catalog, no grant, reset", reset.Reset()),
                })
                {
                    Assert.That(result.ExitCode, Is.EqualTo(2), result.Output);
                    Assert.That(result.Output, Does.Contain("WSA-RESET\tERROR").And.Contain("SELECT, DELETE"));
                    Assert.That(result.Output, Does.Not.Contain("NOTHING").And.Not.Contain("WOULD-REMOVE")
                        .And.Not.Contain("REMOVED"));
                }
                Assert.That(owner.Client.DatabaseExists(alder), Is.True);
                Assert.That(TempCatalog.ReadEntries(app, catalog).Select(entry => entry.DatabaseName),
                    Is.EqualTo(new[] { alder }));
            }
        }

        [Test]
        [Description("US3-AC7")]
        public void RealCatalog_OwnedByAppRoleAfterOwnerGrant_PreviewsAndRemovesFixture()
        {
            using (var owner = TempCatalog.WithoutDatabase())
            {
                var app = new PsqlClient(PsqlClient.AppRole, PsqlClient.AppPasswordVariable);
                string alder;
                string catalog = AppOwnedCatalog(owner, app, out alder);
                app.Run(catalog, "GRANT SELECT, DELETE ON company TO workshop_provisioner;");
                var reset = new FixtureReset(catalog);

                var preview = Report("app-owned catalog, after grant, preview", reset.Preview());
                Assert.That(preview.ExitCode, Is.EqualTo(0), preview.Output);
                Assert.That(preview.WouldRemove, Is.EqualTo(new[] { alder }), preview.Output);

                var result = Report("app-owned catalog, after grant, reset", reset.Reset());
                Assert.That(result.ExitCode, Is.EqualTo(0), result.Output);
                Assert.That(result.Removed, Is.EqualTo(new[] { alder }), result.Output);
                Assert.That(owner.Client.DatabaseExists(alder), Is.False);
                Assert.That(TempCatalog.ReadEntries(app, catalog), Is.Empty);
            }
        }

        // The provisioner creates the database and workshop_app migrates it, as the application would.
        private static string AppOwnedCatalog(TempCatalog owner, PsqlClient app, out string alder)
        {
            string catalog = TempCatalog.NewTestDatabaseName("realcat");
            owner.CreateDatabase(catalog);
            owner.Client.Run(catalog, "GRANT CREATE ON SCHEMA public TO workshop_app;");
            TempCatalog.ApplySchema(app, catalog);
            alder = Company(owner, "alder");
            TempCatalog.InsertEntry(app, catalog, "ALDER", alder, "ready");
            TestContext.Progress.WriteLine("RealCatalog: database " + catalog + " created by " + PsqlClient.ProvisionerRole
                + ", migrated by " + PsqlClient.AppRole);
            return catalog;
        }

        // Calls the drop rule of the dot-sourced script; names travel as base64 so that none can change the command.
        private static bool[] DropRule(IList<string> names)
        {
            string script = Path.Combine(PsqlClient.FindRepositoryRoot(), "tools", "reset-fixtures.ps1");
            string encoded = string.Join(",", names.Select(name => Convert.ToBase64String(Encoding.UTF8.GetBytes(name))));
            string command = ". '" + script.Replace("'", "''") + "'\n"
                + "foreach ($item in '" + encoded + "'.Split(',')) {\n"
                + "    $name = [System.Text.Encoding]::UTF8.GetString([System.Convert]::FromBase64String($item))\n"
                + "    [Console]::Out.WriteLine((Test-DropRule $name 'wsa_catalog'))\n"
                + "}";
            var start = new ProcessStartInfo("pwsh",
                "-NoProfile -NonInteractive -EncodedCommand " + Convert.ToBase64String(Encoding.Unicode.GetBytes(command)))
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
            };
            using (var process = Process.Start(start))
            {
                var output = process.StandardOutput.ReadToEndAsync();
                if (!process.WaitForExit(60000))
                {
                    process.Kill();
                    throw new HarnessException("The drop rule did not end within 60 seconds.");
                }
                var answers = output.Result.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                Assert.That(answers.Length, Is.EqualTo(names.Count), "RED: the script gave no drop rule answers");
                return answers.Select(bool.Parse).ToArray();
            }
        }
    }
}
