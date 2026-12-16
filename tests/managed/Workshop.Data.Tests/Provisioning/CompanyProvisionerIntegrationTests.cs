using System;
using Npgsql;
using NUnit.Framework;
using Workshop.Core.Company;
using Workshop.Data.Connections;
using Workshop.Data.Provisioning;
using Workshop.Data.Tests.Migrations.Support;
using Workshop.Data.Tests.Proof;

namespace Workshop.Data.Tests.Provisioning
{
    [TestFixture]
    [Category("Integration")]
    public class CompanyProvisionerIntegrationTests
    {
        private static readonly Guid CompanyId = new Guid("c3f6c619-76c0-4ce8-ab6c-80052b2fdd22");

        [Test]
        [Description("US1-AC2, FR-007: the profile reads back trimmed, dated, with five account mappings from V002")]
        public void Profile_WriteAfterMigrate_ReadsBackTrimmedNameDateAndFiveAccountMappings()
        {
            using (MigratedDatabase company = MigratedDatabase.Company())
            {
                CompanyProvisioner provisioner = Provisioner(company);

                CompanyStepOutcome outcome = provisioner.WriteProfile(CompanyId, "ALDER", "  Alder Workshop  ", new DateTime(2026, 7, 1));

                Assert.That(outcome.IsSuccess, Is.True, "RED: " + outcome.Detail);
                Assert.That(company.Rows("SELECT display_name FROM company_profile"), Is.EqualTo(new[] { "Alder Workshop" }), "RED: trimmed name");
                Assert.That(company.Rows("SELECT first_posting_date::text FROM company_profile"), Is.EqualTo(new[] { "2026-07-01" }), "RED: date");
                Assert.That(company.Rows("SELECT role FROM account_mapping ORDER BY role"), Has.Count.EqualTo(5), "RED: five mappings");
            }
        }

        [Test]
        [Description("FR-008: a fresh starter-chart company with matching version, roles and identity validates")]
        public void Validate_FreshStarterChartCompany_Passes()
        {
            using (MigratedDatabase company = MigratedDatabase.Company())
            {
                CompanyProvisioner provisioner = Provisioner(company);
                Assert.That(provisioner.WriteProfile(CompanyId, "ALDER", "Alder Workshop", new DateTime(2026, 7, 1)).IsSuccess, Is.True, "RED: profile");

                // The schema_info row is seeded as db/fixtures/reference_workflow.sql does; no migration inserts it.
                company.Execute(
                    "INSERT INTO schema_info (version, company_id) VALUES (@version, @company_id)",
                    new NpgsqlParameter("version", ProvisioningSchema.RequiredVersion),
                    new NpgsqlParameter("company_id", CompanyId));

                CompanyStepOutcome outcome = provisioner.ValidateCompany(CompanyId);

                Assert.That(outcome.IsSuccess, Is.True, "RED: " + outcome.Detail);
            }
        }

        private static CompanyProvisioner Provisioner(MigratedDatabase company)
        {
            var name = DatabaseName.Create(company.Name);
            ConnectionSettings settings = ProofEnvironment.Provisioner();
            return new CompanyProvisioner(new CompanyDatabaseReader(settings, name), new CompanyDatabaseWriter(settings, name));
        }
    }
}
