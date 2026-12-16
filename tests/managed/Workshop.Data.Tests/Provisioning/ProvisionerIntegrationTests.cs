using System;
using System.Collections.Generic;
using System.Linq;
using Npgsql;
using NUnit.Framework;
using Workshop.Core.Company;
using Workshop.Data.Catalog;
using Workshop.Data.Connections;
using Workshop.Data.Provisioning;
using Workshop.Data.Tests.Fixtures;
using Workshop.Data.Tests.Migrations.Support;
using Workshop.Data.Tests.Proof;
using Workshop.Data.Tests.Provisioning.Fakes;

namespace Workshop.Data.Tests.Provisioning
{
    [TestFixture]
    [Category("Integration")]
    public class ProvisionerIntegrationTests
    {
        private const string FirstPostingDate = "2026-07-01";

        [Test]
        [Description("US1-AC1: a valid request ends ready with schema version 2 and a chooser entry")]
        public void Provision_ValidRequest_EndsReadyWithSchemaVersionAndChooserEntry()
        {
            using (MigratedDatabase catalog = MigratedDatabase.Catalog())
            {
                ConnectionSettings settings = ProofEnvironment.Provisioner();
                var catalogName = DatabaseName.Create(catalog.Name);
                ProvisionResult result = Provisioner.Create(settings, catalogName, new NoProvisionFaultPoints(), new ProvisionLog(line => { }), new FakeProvisionProgress(), new FakeSessionTokenValidator("session-token"))
                    .Provision(new ProvisionRequest("Alder Workshop", "alder", FirstPostingDate, "session-token"));

                try
                {
                    Assert.That(result.IsSuccess, Is.True, "RED: " + result.Message);

                    var repository = new CatalogRepository(settings, catalogName);
                    CatalogRow row = repository.FindByCompanyId(result.CompanyId.Value);
                    Assert.That(row.Status, Is.EqualTo(ProvisionState.Ready), "RED: status");
                    Assert.That(row.SchemaVersion, Is.EqualTo(ProvisioningSchema.RequiredVersion), "RED: schema version");
                    Assert.That(repository.ListReady().Any(r => r.Code == "ALDER"), Is.True, "RED: chooser entry");
                }
                finally
                {
                    DropCompany(settings, result);
                }
            }
        }

        [Test]
        [Description("US1-AC2: a padded display name is stored trimmed; five account mappings are present")]
        public void Provision_PaddedDisplayName_StoresTrimmedNameAndFiveAccounts()
        {
            using (MigratedDatabase catalog = MigratedDatabase.Catalog())
            {
                ConnectionSettings settings = ProofEnvironment.Provisioner();
                var catalogName = DatabaseName.Create(catalog.Name);
                ProvisionResult result = Provisioner.Create(settings, catalogName, new NoProvisionFaultPoints(), new ProvisionLog(line => { }), new FakeProvisionProgress(), new FakeSessionTokenValidator("session-token"))
                    .Provision(new ProvisionRequest("  Alder Workshop\t", "alder", FirstPostingDate, "session-token"));

                try
                {
                    Assert.That(result.IsSuccess, Is.True, "RED: " + result.Message);

                    DatabaseName company = Provisioner.CompanyDatabaseFor(result.CompanyId.Value);
                    Assert.That(ReadScalar(settings, company, "SELECT display_name FROM company_profile"), Is.EqualTo("Alder Workshop"), "RED: trimmed name");
                    Assert.That(new CompanyDatabaseReader(settings, company).ReadRoleCodes(), Has.Count.EqualTo(5), "RED: five mappings");
                }
                finally
                {
                    DropCompany(settings, result);
                }
            }
        }

        [Test]
        [Description("US1-AC8: the first posting date reads back unchanged with session time zones UTC and UTC-12")]
        public void Provision_FirstPostingDate_ReadsBackUnchangedInUtcAndUtcMinus12()
        {
            using (MigratedDatabase catalog = MigratedDatabase.Catalog())
            {
                ConnectionSettings settings = ProofEnvironment.Provisioner();
                var catalogName = DatabaseName.Create(catalog.Name);
                ProvisionResult result = Provisioner.Create(settings, catalogName, new NoProvisionFaultPoints(), new ProvisionLog(line => { }), new FakeProvisionProgress(), new FakeSessionTokenValidator("session-token"))
                    .Provision(new ProvisionRequest("Alder Workshop", "alder", FirstPostingDate, "session-token"));

                try
                {
                    Assert.That(result.IsSuccess, Is.True, "RED: " + result.Message);

                    DatabaseName company = Provisioner.CompanyDatabaseFor(result.CompanyId.Value);
                    var expected = new DateTime(2026, 7, 1);
                    foreach (string zone in new[] { "UTC", "Etc/GMT+12" })
                    {
                        ConnectionSettings zoned = WithTimeZone(settings, zone);
                        Assert.That(ReadDate(zoned, company), Is.EqualTo(expected), "RED: first posting date in " + zone);
                    }
                }
                finally
                {
                    DropCompany(settings, result);
                }
            }
        }

        [Test]
        [Description("US3-AC1: a padded lower-case code is stored upper-case and the company ends ready")]
        public void Provision_PaddedLowerCaseCode_StoresUpperCaseAndReady()
        {
            AssertCodeStoredAndReady(" alder ", "ALDER");
        }

        [Test]
        [Description("US3-AC14: a tab-padded code is stored as ALDER and the company ends ready")]
        public void Provision_TabPaddedCode_StoresAlderAndReady()
        {
            AssertCodeStoredAndReady("\talder\t", "ALDER");
        }

        private static void AssertCodeStoredAndReady(string code, string expected)
        {
            using (MigratedDatabase catalog = MigratedDatabase.Catalog())
            {
                ConnectionSettings settings = ProofEnvironment.Provisioner();
                var catalogName = DatabaseName.Create(catalog.Name);
                ProvisionResult result = Provisioner.Create(settings, catalogName, new NoProvisionFaultPoints(), new ProvisionLog(line => { }), new FakeProvisionProgress(), new FakeSessionTokenValidator("session-token"))
                    .Provision(new ProvisionRequest("Alder Workshop", code, FirstPostingDate, "session-token"));

                try
                {
                    Assert.That(result.IsSuccess, Is.True, "RED: " + result.Message);

                    var repository = new CatalogRepository(settings, catalogName);
                    CatalogRow row = repository.FindByCompanyId(result.CompanyId.Value);
                    Assert.That(row.Code, Is.EqualTo(expected), "RED: stored code");
                    Assert.That(row.Status, Is.EqualTo(ProvisionState.Ready), "RED: status");
                }
                finally
                {
                    DropCompany(settings, result);
                }
            }
        }

        private static ConnectionSettings WithTimeZone(ConnectionSettings settings, string zone)
        {
            return new ConnectionSettings
            {
                Host = settings.Host,
                Port = settings.Port,
                Role = settings.Role,
                Password = settings.Password,
                ConnectTimeoutSeconds = settings.ConnectTimeoutSeconds,
                SessionTimeZone = zone,
            };
        }

        private static string ReadScalar(ConnectionSettings settings, DatabaseName database, string sql)
        {
            using (NpgsqlConnection connection = NpgsqlConnectionFactory.Open(settings, database))
            using (var command = new NpgsqlCommand(sql, connection))
            {
                return (string)command.ExecuteScalar();
            }
        }

        private static DateTime ReadDate(ConnectionSettings settings, DatabaseName database)
        {
            using (NpgsqlConnection connection = NpgsqlConnectionFactory.Open(settings, database))
            using (var command = new NpgsqlCommand("SELECT first_posting_date FROM company_profile", connection))
            {
                return (DateTime)command.ExecuteScalar();
            }
        }

        private static void DropCompany(ConnectionSettings settings, ProvisionResult result)
        {
            if (!result.IsSuccess)
            {
                return;
            }

            NpgsqlConnection.ClearAllPools();
            PgTestDatabase.Drop(settings, Provisioner.CompanyDatabaseFor(result.CompanyId.Value));
        }
    }
}
