using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Workshop.Core.Company;
using Workshop.Data.Catalog;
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
        private const string CatalogName = "wsa_catalog_wsa08";
        private const string Database = "wsa_c_c3f6c61976c04ce8ab6c80052b2fdd22";
        private const string ValidToken = "session-token";

        [Test]
        [Description("PO-01: reserve, CREATE, creator record, migrate, validate, mark ready, with the FR-017 hook names in that order")]
        public void Provision_ValidRequest_WritesStepsInOrder()
        {
            var rig = new Rig();

            ProvisionResult result = rig.Provisioner.Provision(Request());

            Assert.That(result.IsSuccess, Is.True, "RED: Provision did not succeed: " + result.Message);
            Assert.That(result.CompanyId, Is.EqualTo(CompanyId), "RED: company identity");
            Assert.That(result.SchemaVersion, Is.EqualTo(ProvisioningSchema.RequiredVersion), "RED: schema version");

            var expected = new List<string>
            {
                "reserve ALDER",
                "exec CREATE DATABASE \"" + Database + "\"",
                "write " + Database,
                "mark-provisioning " + CompanyId,
#if WSA_TEST_HOOKS
                "hook provision.after_create_db",
#endif
                "migrate " + Database,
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

            Assert.That(rig.Order, Is.EqualTo(expected), "RED: write order");
        }

        [Test]
        [Description("PO-02a: a removal that leaves the database keeps the pointer and names the leftover")]
        public void Provision_RemovalLeavesDatabase_KeepsPointerAndNamesLeftover()
        {
            var rig = new Rig();
            rig.Reader.SchemaVersion = 1;
            rig.State.Next = DatabaseState.Exists;

            ProvisionResult result = rig.Provisioner.Provision(Request());

            Assert.That(result.IsSuccess, Is.False, "RED: the attempt fails");
            Assert.That(result.Category, Is.EqualTo(ProvisionCategory.ValidationFailed), "RED: validation category");
            Assert.That(result.Message, Does.Contain(Database), "RED: the leftover database is named");
            Assert.That(rig.Admin.CallLog, Does.Contain("exec DROP DATABASE \"" + Database + "\""), "RED: removal runs on the verified creator match");

            CatalogRow row = rig.Catalog.FindByCompanyId(CompanyId);
            Assert.That(row.Status, Is.EqualTo(ProvisionState.Failed), "RED: row marked failed");
            Assert.That(row.CreatorOperationId, Is.EqualTo(OperationId), "RED: pointer kept");
        }

        [Test]
        [Description("PO-02b: a verified absent database clears the pointer and marks the row failed")]
        public void Provision_RemovalVerifiedAbsent_ClearsPointerAndMarksFailed()
        {
            var rig = new Rig();
            rig.Reader.SchemaVersion = 1;
            rig.State.Next = DatabaseState.Absent;

            ProvisionResult result = rig.Provisioner.Provision(Request());

            Assert.That(result.IsSuccess, Is.False, "RED: the attempt fails");
            Assert.That(result.Category, Is.EqualTo(ProvisionCategory.ValidationFailed), "RED: validation category");
            Assert.That(result.Message, Does.Not.Contain("leftover"), "RED: no leftover is reported");

            CatalogRow row = rig.Catalog.FindByCompanyId(CompanyId);
            Assert.That(row.Status, Is.EqualTo(ProvisionState.Failed), "RED: row marked failed");
            Assert.That(row.CreatorOperationId, Is.Null, "RED: pointer cleared");
        }

        [Test]
        [Description("PO-06: a refused failed mark keeps the provisioning state and names the catalog")]
        public void Provision_MarkFailedRefused_KeepsProvisioningAndNamesCatalog()
        {
            var rig = new Rig();
            rig.Reader.SchemaVersion = 1;
            rig.State.Next = DatabaseState.Absent;
            rig.Catalog.RefuseMarkFailed = true;

            ProvisionResult result = rig.Provisioner.Provision(Request());

            Assert.That(result.IsSuccess, Is.False, "RED: the attempt fails");
            Assert.That(result.Message, Does.Contain("Catalog '" + CatalogName + "'"), "RED: the catalog is named");

            CatalogRow row = rig.Catalog.FindByCompanyId(CompanyId);
            Assert.That(row.Status, Is.EqualTo(ProvisionState.Provisioning), "RED: provisioning state kept");
        }

        [Test]
        [Description("PO-07: a call without a valid session token reserves nothing, creates nothing and writes nothing")]
        public void Provision_WithoutSessionToken_ReservesNothing()
        {
            var rig = new Rig();

            ProvisionResult result = rig.Provisioner.Provision(new ProvisionRequest("Alder Trading", "alder", "2026-07-01", "not-a-session"));

            Assert.That(result.IsSuccess, Is.False, "RED: the call is refused");
            Assert.That(result.Category, Is.EqualTo(ProvisionCategory.InvalidInput), "RED: refusal category");
            Assert.That(rig.Order, Is.Empty, "RED: no catalog, server or record call runs before the token check");
        }

        [Test]
        [Description("CREATE refusal maps to database creation failed, clears the pointer and drops nothing")]
        public void Provision_CreateRefused_MapsToCategoryAndClearsPointer()
        {
            var rig = new Rig();
            rig.Admin.RefusedPrefix = "CREATE DATABASE";

            ProvisionResult result = rig.Provisioner.Provision(Request());

            Assert.That(result.IsSuccess, Is.False, "RED: the attempt fails without throwing");
            Assert.That(result.Category, Is.EqualTo(ProvisionCategory.DatabaseCreationFailed), "RED: category");

            CatalogRow row = rig.Catalog.FindByCompanyId(CompanyId);
            Assert.That(row.Status, Is.EqualTo(ProvisionState.Failed), "RED: row marked failed");
            Assert.That(row.CreatorOperationId, Is.Null, "RED: pointer cleared, nothing was created");
            Assert.That(rig.Order.Any(step => step.Contains("DROP")), Is.False, "RED: no removal runs");
        }

        [Test]
        [Description("A refused creator record maps to database creation failed and keeps the database as a leftover")]
        public void Provision_CreatorRecordRefused_MapsToCategoryAndKeepsLeftover()
        {
            var rig = new Rig();
            rig.Records.RefuseWrite = true;
            rig.State.Next = DatabaseState.Exists;

            ProvisionResult result = rig.Provisioner.Provision(Request());

            Assert.That(result.IsSuccess, Is.False, "RED: the attempt fails without throwing");
            Assert.That(result.Category, Is.EqualTo(ProvisionCategory.DatabaseCreationFailed), "RED: category");
            Assert.That(result.Message, Does.Contain(Database), "RED: the leftover database is named");
            Assert.That(rig.Order.Any(step => step.Contains("DROP")), Is.False, "RED: no verifiable creator, so no removal");

            CatalogRow row = rig.Catalog.FindByCompanyId(CompanyId);
            Assert.That(row.CreatorOperationId, Is.EqualTo(OperationId), "RED: pointer kept");
        }

        private static ProvisionRequest Request()
        {
            return new ProvisionRequest("Alder Trading", "alder", "2026-07-01", ValidToken);
        }

        /// <summary>One provisioner with fakes that share a single call log, so tests can assert the order of writes.</summary>
        private sealed class Rig
        {
            private readonly Queue<Guid> _ids = new Queue<Guid>(new[] { OperationId, CompanyId });

            public Rig()
            {
                Order = new List<string>();
                Reader = new FakeCompanyDatabaseReader(Order)
                {
                    SchemaVersion = ProvisioningSchema.RequiredVersion,
                    RoleCodes = new List<string> { "AR", "SALES", "INVENTORY", "COGS", "OPENING_BALANCE" },
                    CompanyIdentity = CompanyId,
                };
                Writer = new FakeCompanyDatabaseWriter(Order);
                Catalog = new FakeCatalogRepository(Order);
                Admin = new FakeAdminConnection(Order);
                Records = new FakeCreatorRecordStore(Order);
                State = new FakeDatabaseStateChecker(Order);

                Provisioner = new Provisioner(
                    Catalog,
                    new DatabaseCreator(Admin),
                    Records,
                    new FakeCompanyMigrator(Order),
                    database => new CompanyProvisioner(Reader, Writer),
                    new FakeProvisionFaultPoints(Order),
                    new ProvisionLog(line => { }),
                    new FakeProvisionProgress(),
                    new FakeSessionTokenValidator(ValidToken),
                    State,
                    CatalogName,
                    () => _ids.Dequeue(),
                    MigrationRunner.SupportedSchemaVersion);
            }

            public List<string> Order { get; }

            public FakeCompanyDatabaseReader Reader { get; }

            public FakeCompanyDatabaseWriter Writer { get; }

            public FakeCatalogRepository Catalog { get; }

            public FakeAdminConnection Admin { get; }

            public FakeCreatorRecordStore Records { get; }

            public FakeDatabaseStateChecker State { get; }

            public Provisioner Provisioner { get; }
        }
    }
}
