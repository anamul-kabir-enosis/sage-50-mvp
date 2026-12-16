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
    public class ProvisionerOrchestrationTests
    {
        private static readonly Guid OperationId = new Guid("3f2c9a1e-5b7d-4e8f-9a0b-1c2d3e4f5a6b");
        private static readonly Guid CompanyId = new Guid("c3f6c619-76c0-4ce8-ab6c-80052b2fdd22");

        [Test]
        [Description("PO-01: reserve, CREATE, creator record, migrate, validate, mark ready, with the FR-017 hook names in that order")]
        public void Provision_ValidRequest_WritesStepsInOrder()
        {
            var order = new List<string>();
            var ids = new Queue<Guid>(new[] { OperationId, CompanyId });
            var roles = new List<string> { "AR", "SALES", "INVENTORY", "COGS", "OPENING_BALANCE" };
            var reader = new FakeCompanyDatabaseReader(order)
            {
                SchemaVersion = ProvisioningSchema.RequiredVersion,
                RoleCodes = roles,
                CompanyIdentity = CompanyId,
            };
            var writer = new FakeCompanyDatabaseWriter(order);

            var provisioner = new Provisioner(
                new FakeCatalogRepository(order),
                new DatabaseCreator(new FakeAdminConnection(order)),
                new FakeCreatorRecordStore(order),
                new FakeCompanyMigrator(order),
                database => new CompanyProvisioner(reader, writer),
                new FakeProvisionFaultPoints(order),
                new ProvisionLog(line => { }),
                new FakeProvisionProgress(),
                () => ids.Dequeue(),
                MigrationRunner.SupportedSchemaVersion);

            ProvisionResult result = provisioner.Provision(new ProvisionRequest("Alder Trading", "alder", "2026-07-01", "session-token"));

            Assert.That(result.IsSuccess, Is.True, "RED: Provision did not succeed: " + result.Message);
            Assert.That(result.CompanyId, Is.EqualTo(CompanyId), "RED: company identity");
            Assert.That(result.SchemaVersion, Is.EqualTo(ProvisioningSchema.RequiredVersion), "RED: schema version");

            string databaseName = "wsa_c_" + CompanyId.ToString("N");
            var expected = new List<string>
            {
                "reserve ALDER",
                "exec CREATE DATABASE \"" + databaseName + "\"",
                "write " + databaseName,
                "mark-provisioning " + CompanyId,
#if WSA_TEST_HOOKS
                "hook provision.after_create_db",
#endif
                "migrate " + databaseName,
                "write-profile ALDER",
#if WSA_TEST_HOOKS
                "hook provision.migrate",
#endif
                "read-schema",
                "read-roles",
                "read-identity",
#if WSA_TEST_HOOKS
                "hook provision.validate",
                "hook provision.before_ready",
#endif
                "mark-ready " + CompanyId,
            };

            Assert.That(order, Is.EqualTo(expected), "RED: write order");
        }
    }
}
