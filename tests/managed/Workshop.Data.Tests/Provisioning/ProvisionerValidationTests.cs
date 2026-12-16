using System;
using System.Collections.Generic;
using NUnit.Framework;
using Workshop.Core.Company;
using Workshop.Data.Migrations;
using Workshop.Data.Provisioning;
using Workshop.Data.Tests.Provisioning.Fakes;

namespace Workshop.Data.Tests.Provisioning
{
    [TestFixture]
    [Category("Unit")]
    public class ProvisionerValidationTests
    {
        private static readonly Guid CompanyId = new Guid("c3f6c619-76c0-4ce8-ab6c-80052b2fdd22");
        private const string CatalogName = "wsa_catalog_wsa08";
        private const string ValidToken = "session-token";

        [Test]
        [Description("US3-AC2: a two-character code is refused, and nothing is reserved")]
        public void Provision_TwoCharacterCode_ReservesNothing()
        {
            AssertRefusedBeforeAnyWrite(new ProvisionRequest("Alder Trading", "al", "2026-07-01", ValidToken), "code");
        }

        [Test]
        [Description("US3-AC4: a code that starts with a digit is refused, and nothing is reserved")]
        public void Provision_DigitLeadingCode_ReservesNothing()
        {
            AssertRefusedBeforeAnyWrite(new ProvisionRequest("Alder Trading", "1alder", "2026-07-01", ValidToken), "code");
        }

        [Test]
        [Description("US3-AC5: a code with a hyphen is refused, and nothing is reserved")]
        public void Provision_HyphenInCode_ReservesNothing()
        {
            AssertRefusedBeforeAnyWrite(new ProvisionRequest("Alder Trading", "al-der", "2026-07-01", ValidToken), "code");
        }

        [Test]
        [Description("US3-AC8: a blank display name is refused, and nothing is reserved")]
        public void Provision_BlankDisplayName_ReservesNothing()
        {
            AssertRefusedBeforeAnyWrite(new ProvisionRequest("  \t ", "alder", "2026-07-01", ValidToken), "display name");
        }

        [Test]
        [Description("FR-003: a catalog CHECK refusal on the code is reported as invalid input naming the field, and no database is created")]
        public void Provision_CatalogRejectsCodeByCheck_ReturnsInvalidInputNamingCode()
        {
            var rig = new Rig();
            rig.Catalog.RejectInputField = "code";

            ProvisionResult result = rig.Provisioner.Provision(new ProvisionRequest("Alder Trading", "alder", "2026-07-01", ValidToken));

            Assert.That(result.IsSuccess, Is.False, "RED: the attempt is refused");
            Assert.That(result.Category, Is.EqualTo(ProvisionCategory.InvalidInput), "RED: invalid-input category");
            Assert.That(result.Message, Does.Contain("code"), "RED: the message names the field");
            Assert.That(rig.Order.Exists(step => step.StartsWith("exec CREATE", StringComparison.Ordinal)), Is.False, "RED: no database is created");
        }

        private static void AssertRefusedBeforeAnyWrite(ProvisionRequest request, string field)
        {
            var rig = new Rig();

            ProvisionResult result = rig.Provisioner.Provision(request);

            Assert.That(result.IsSuccess, Is.False, "RED: the request is refused");
            Assert.That(result.Category, Is.EqualTo(ProvisionCategory.InvalidInput), "RED: invalid-input category");
            Assert.That(result.Message, Does.Contain(field), "RED: the message names the field");
            Assert.That(rig.Order, Is.Empty, "RED: no catalog, server or record call runs");
        }

        /// <summary>One provisioner with fakes that share a single call log, so tests can assert that no write ran.</summary>
        private sealed class Rig
        {
            public Rig()
            {
                Order = new List<string>();
                Catalog = new FakeCatalogRepository(Order);
                var reader = new FakeCompanyDatabaseReader(Order);
                var writer = new FakeCompanyDatabaseWriter(Order);

                Provisioner = new Provisioner(
                    Catalog,
                    new DatabaseCreator(new FakeAdminConnection(Order)),
                    new FakeCreatorRecordStore(Order),
                    new FakeCompanyMigrator(Order),
                    database => new CompanyProvisioner(reader, writer),
                    new FakeProvisionFaultPoints(Order),
                    new ProvisionLog(line => { }),
                    new FakeProvisionProgress(),
                    new FakeSessionTokenValidator(ValidToken),
                    new FakeDatabaseStateChecker(Order),
                    CatalogName,
                    () => CompanyId,
                    MigrationRunner.SupportedSchemaVersion);
            }

            public List<string> Order { get; }

            public FakeCatalogRepository Catalog { get; }

            public Provisioner Provisioner { get; }
        }
    }
}
