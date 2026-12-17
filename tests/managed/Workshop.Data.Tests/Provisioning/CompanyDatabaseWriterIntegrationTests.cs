using System;
using Npgsql;
using NUnit.Framework;
using Workshop.Data.Connections;
using Workshop.Data.Migrations;
using Workshop.Data.Provisioning;
using Workshop.Data.Tests.Migrations.Support;
using Workshop.Data.Tests.Proof;

namespace Workshop.Data.Tests.Provisioning
{
    [TestFixture]
    [Category("Integration")]
    public class CompanyDatabaseWriterIntegrationTests
    {
        private static readonly Guid CompanyId = new Guid("c3f6c619-76c0-4ce8-ab6c-80052b2fdd22");

        [Test]
        [Description("FR-008: schema_info holds the highest applied migration, not a constant")]
        public void InsertProfile_AfterPartialMigration_StoresAppliedVersion()
        {
            using (var company = MigratedDatabase.Empty())
            {
                new MigrationRunner().Run(company.Connection, MigrationSet.Company.UpTo(2));

                Writer(company).InsertProfile(CompanyId, "ALDER", "Alder Workshop", new DateTime(2026, 1, 1));

                Assert.That(company.Rows("SELECT version FROM schema_info"), Is.EqualTo(new[] { "2" }));
            }
        }

        [Test]
        [Description("FR-008: a database with no applied migration gets no schema_info row")]
        public void InsertProfile_NoMigrationApplied_IsRefused()
        {
            using (var company = MigratedDatabase.Company())
            {
                company.Execute("DELETE FROM schema_migrations");

                Assert.Throws<PostgresException>(() => Writer(company).InsertProfile(CompanyId, "ALDER", "Alder Workshop", new DateTime(2026, 1, 1)));
                Assert.That(company.Rows("SELECT count(*) FROM schema_info"), Is.EqualTo(new[] { "0" }));
            }
        }

        [Test]
        [Description("FR-007: a refused profile leaves no schema_info row")]
        public void InsertProfile_RefusedProfile_RollsBackSchemaInfo()
        {
            using (var company = MigratedDatabase.Company())
            {
                Assert.Throws<PostgresException>(() => Writer(company).InsertProfile(CompanyId, "ALDER", "   ", new DateTime(2026, 1, 1)));

                Assert.That(company.Rows("SELECT count(*) FROM schema_info"), Is.EqualTo(new[] { "0" }));
                Assert.That(company.Rows("SELECT count(*) FROM company_profile"), Is.EqualTo(new[] { "0" }));
            }
        }

        private static CompanyDatabaseWriter Writer(MigratedDatabase company)
        {
            return new CompanyDatabaseWriter(ProofEnvironment.Provisioner(), DatabaseName.Create(company.Name));
        }
    }
}
