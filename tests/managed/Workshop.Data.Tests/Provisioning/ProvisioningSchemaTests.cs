using NUnit.Framework;
using Workshop.Core.Company;
using Workshop.Data.Migrations;

namespace Workshop.Data.Tests.Provisioning
{
    [TestFixture]
    [Category("Unit")]
    public class ProvisioningSchemaTests
    {
        [Test]
        [Description("PO-09, G-6")]
        public void RequiredVersion_EqualsMigrationRunnerSupportedVersion()
        {
            Assert.That(ProvisioningSchema.RequiredVersion, Is.EqualTo(MigrationRunner.SupportedSchemaVersion));
        }
    }
}
