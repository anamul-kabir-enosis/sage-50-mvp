using System;
using NUnit.Framework;
using Workshop.Core.Company;
using Workshop.Data.Provisioning;
using Workshop.Data.Tests.Provisioning.Fakes;

namespace Workshop.Data.Tests.Provisioning
{
    [TestFixture]
    [Category("Unit")]
    public class CompanyProvisionerProfileTests
    {
        private static readonly Guid CompanyId = new Guid("c3f6c619-76c0-4ce8-ab6c-80052b2fdd22");

        [Test]
        [Description("US1-AC2 managed portion: one profile row with the trimmed name and the first posting date")]
        public void WriteProfile_ValidRequest_InsertsOneProfileRowWithTrimmedNameAndDate()
        {
            var writer = new FakeCompanyDatabaseWriter();
            var provisioner = new CompanyProvisioner(new FakeCompanyDatabaseReader(), writer);

            CompanyStepOutcome outcome = provisioner.WriteProfile(CompanyId, "ALDER", "  Alder Trading\t", new DateTime(2026, 7, 1));

            Assert.That(outcome.IsSuccess, Is.True, "RED: " + outcome.Detail);
            Assert.That(writer.Inserts, Has.Count.EqualTo(1), "RED: one profile row");
            Assert.That(writer.Inserts[0].CompanyId, Is.EqualTo(CompanyId), "RED: company identity");
            Assert.That(writer.Inserts[0].Code, Is.EqualTo("ALDER"), "RED: code");
            Assert.That(writer.Inserts[0].DisplayName, Is.EqualTo("Alder Trading"), "RED: trimmed display name");
            Assert.That(writer.Inserts[0].FirstPostingDate.Date, Is.EqualTo(new DateTime(2026, 7, 1)), "RED: first posting date");
        }

        [Test]
        [Description("PO-16, FR-007, E2: a refused profile insert is migration failed")]
        public void WriteProfile_InsertRefused_IsMigrationFailed()
        {
            var writer = new FakeCompanyDatabaseWriter { Refuse = true };
            var provisioner = new CompanyProvisioner(new FakeCompanyDatabaseReader(), writer);

            CompanyStepOutcome outcome = provisioner.WriteProfile(CompanyId, "ALDER", "Alder Trading", new DateTime(2026, 7, 1));

            Assert.That(outcome.IsSuccess, Is.False, "RED: refused insert reported success");
            Assert.That(outcome.Category, Is.EqualTo(ProvisionCategory.MigrationFailed), "RED: category");
        }
    }
}
