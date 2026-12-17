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
        private static readonly Guid RetryOperationId = new Guid("7b1d4e2c-8a3f-4c5d-9e6a-2f1b0c9d8e7a");
        private static readonly Guid SpareId = new Guid("0a4c8e6f-2d1b-4f3a-8c5e-7d9b1a2c3e4f");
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
            Assert.That(result.Category, Is.EqualTo(ProvisionCategory.DatabaseCreationFailed), "RED: refused failed mark category");

            CatalogRow row = rig.Catalog.FindByCompanyId(CompanyId);
            Assert.That(row.Status, Is.EqualTo(ProvisionState.Provisioning), "RED: provisioning state kept");
        }

        [Test]
        [Description("FR-012 (US2-AC3): a retry for a failed row without a leftover takes the row over with its identity and database name, and runs the attempt")]
        public void Provision_RetryAfterCleanedFailure_TakesOverWithSameIdentity()
        {
            var rig = new Rig();
            rig.Reader.SchemaVersion = 1;
            rig.State.Next = DatabaseState.Absent;
            rig.Provisioner.Provision(Request());

            rig.Reader.SchemaVersion = ProvisioningSchema.RequiredVersion;
            QueueRetry(rig);
            int before = rig.Order.Count;

            ProvisionResult result = rig.Provisioner.Provision(Request());

            Assert.That(result.IsSuccess, Is.True, "RED: the retry succeeds: " + result.Message);
            Assert.That(result.CompanyId, Is.EqualTo(CompanyId), "RED: company identity kept");

            List<string> retry = rig.Order.Skip(before).ToList();
            Assert.That(retry, Does.Contain("takeover ALDER"), "RED: the failed row is taken over");
            Assert.That(retry, Does.Contain("exec CREATE DATABASE \"" + Database + "\""), "RED: the attempt creates the same database name");

            CatalogRow row = rig.Catalog.FindByCompanyId(CompanyId);
            Assert.That(row.Status, Is.EqualTo(ProvisionState.Ready), "RED: row ready");
            Assert.That(row.DatabaseName, Is.EqualTo(Database), "RED: database name kept");
        }

        [Test]
        [Description("Operator decision: a takeover of a failed row gives the row the new request's display name and first posting date, keeping the company identity and database name")]
        public void Provision_RetryWithNewNameAndDate_TakeoverUpdatesCatalogRow()
        {
            var rig = new Rig();
            rig.Reader.SchemaVersion = 1;
            rig.State.Next = DatabaseState.Absent;
            rig.Provisioner.Provision(Request());

            rig.Reader.SchemaVersion = ProvisioningSchema.RequiredVersion;
            QueueRetry(rig);

            ProvisionResult result = rig.Provisioner.Provision(new ProvisionRequest("Alder Holdings", "alder", "2026-08-01", ValidToken));

            Assert.That(result.IsSuccess, Is.True, "RED: the retry succeeds: " + result.Message);
            CatalogRow row = rig.Catalog.FindByCompanyId(CompanyId);
            Assert.That(row.DisplayName, Is.EqualTo("Alder Holdings"), "RED: display name from the new request");
            Assert.That(row.FirstPostingDate, Is.EqualTo(new DateTime(2026, 8, 1)), "RED: first posting date from the new request");
            Assert.That(row.DatabaseName, Is.EqualTo(Database), "RED: database name kept");
            Assert.That(row.CompanyId, Is.EqualTo(CompanyId), "RED: company identity kept");
        }

        [TestCase(DatabaseState.Exists)]
        [TestCase(DatabaseState.Unknown)]
        [Description("FR-019 (US2-AC8, US2-AC19 to AC21): a retry while a leftover or an unknown state remains is refused, creates nothing and names the database")]
        public void Provision_RetryWithLeftoverOrUnknownState_RefusesWithoutCreating(DatabaseState state)
        {
            var rig = new Rig();
            rig.Reader.SchemaVersion = 1;
            rig.State.Next = state;
            rig.Provisioner.Provision(Request());

            rig.Reader.SchemaVersion = ProvisioningSchema.RequiredVersion;
            QueueRetry(rig);
            int before = rig.Order.Count;

            ProvisionResult result = rig.Provisioner.Provision(Request());

            Assert.That(result.IsSuccess, Is.False, "RED: the retry is refused");
            Assert.That(result.Category, Is.EqualTo(ProvisionCategory.DatabaseCreationFailed), "RED: refusal category");
            Assert.That(result.Message, Does.Contain(Database), "RED: the database is named");

            List<string> retry = rig.Order.Skip(before).ToList();
            Assert.That(retry.Where(step => !step.StartsWith("state ", StringComparison.Ordinal)), Is.Empty, "RED: nothing is created, written or removed");

            CatalogRow row = rig.Catalog.FindByCompanyId(CompanyId);
            Assert.That(row.Status, Is.EqualTo(ProvisionState.Failed), "RED: row stays failed");
            Assert.That(row.CreatorOperationId, Is.EqualTo(OperationId), "RED: pointer kept");
        }

        [Test]
        [Description("FR-019 then FR-012: after a leftover is verified absent, the next retry clears the pointer and then takes the row over")]
        public void Provision_RetryAfterLeftoverVerifiedAbsent_ClearsPointerThenTakesOver()
        {
            var rig = new Rig();
            rig.Reader.SchemaVersion = 1;
            rig.State.Next = DatabaseState.Exists;
            rig.Provisioner.Provision(Request());

            rig.Reader.SchemaVersion = ProvisioningSchema.RequiredVersion;
            rig.State.Next = DatabaseState.Absent;
            QueueRetry(rig);
            int before = rig.Order.Count;

            ProvisionResult result = rig.Provisioner.Provision(Request());

            Assert.That(result.IsSuccess, Is.True, "RED: the retry succeeds: " + result.Message);
            Assert.That(result.CompanyId, Is.EqualTo(CompanyId), "RED: company identity kept");

            List<string> retry = rig.Order.Skip(before).ToList();
            int clear = retry.IndexOf("clear-pointer " + CompanyId);
            int takeover = retry.IndexOf("takeover ALDER");
            Assert.That(clear, Is.GreaterThanOrEqualTo(0), "RED: pointer cleared after verified absence");
            Assert.That(takeover, Is.GreaterThan(clear), "RED: takeover follows the clear");
        }

        [Test]
        [Description("FR-012: a retry whose database name is held by a foreign database is refused by the server, and nothing is removed")]
        public void Provision_RetryWhenForeignDatabaseHoldsName_RefusesCreateAndRemovesNothing()
        {
            var rig = new Rig();
            rig.Reader.SchemaVersion = 1;
            rig.State.Next = DatabaseState.Absent;
            rig.Provisioner.Provision(Request());

            rig.Reader.SchemaVersion = ProvisioningSchema.RequiredVersion;
            rig.Admin.RefusedPrefix = "CREATE DATABASE";
            QueueRetry(rig);
            int before = rig.Order.Count;

            ProvisionResult result = rig.Provisioner.Provision(Request());

            Assert.That(result.IsSuccess, Is.False, "RED: the retry fails");
            Assert.That(result.Category, Is.EqualTo(ProvisionCategory.DatabaseCreationFailed), "RED: creation category");
            Assert.That(rig.Order.Skip(before).Any(step => step.Contains("DROP")), Is.False, "RED: no removal runs");
            Assert.That(rig.Catalog.FindByCompanyId(CompanyId).Status, Is.EqualTo(ProvisionState.Failed), "RED: row stays failed");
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
        [Description("PO-11 (US5-AC5, US5-AC7): a successful run reports each step in order under one operation identity, and logs each step with that identity")]
        public void Provision_SuccessfulRun_ReportsStepsInOrder()
        {
            var rig = new Rig();

            ProvisionResult result = rig.Provisioner.Provision(Request());

            Assert.That(result.IsSuccess, Is.True, "RED: Provision did not succeed: " + result.Message);
            Assert.That(result.OperationId, Is.EqualTo(OperationId), "RED: result carries the operation identity");

            var expected = new List<string> { "reserve", "create", "record", "mark-provisioning", "migrate", "profile", "validate", "ready" };
            Assert.That(rig.Progress.Steps, Is.EqualTo(expected), "RED: progress steps in order");

            List<string[]> columns = rig.Lines.Select(line => line.Split('\t')).ToList();
            Assert.That(columns.Select(c => c[1]).Distinct().ToList(), Is.EqualTo(new List<string> { OperationId.ToString("D") }), "RED: one operation identity on every log line");
            Assert.That(columns.Select(c => c[3]).ToList(), Is.EqualTo(expected), "RED: log steps in order");
        }

        [Test]
        [Description("PO-12 (US5-AC6): a failure before ready reports validate, then cleanup, then mark failed, under one operation identity")]
        public void Provision_BeforeReadyFailure_ReportsValidateCleanupThenMarkFailed()
        {
            var rig = new Rig();
            rig.Catalog.RefuseMarkReady = true;

            ProvisionResult result = rig.Provisioner.Provision(Request());

            Assert.That(result.IsSuccess, Is.False, "RED: the attempt fails");
            Assert.That(result.OperationId, Is.EqualTo(OperationId), "RED: result carries the operation identity");

            var expected = new List<string> { "reserve", "create", "record", "mark-provisioning", "migrate", "profile", "validate", "remove", "state", "mark-failed" };
            Assert.That(rig.Progress.Steps, Is.EqualTo(expected), "RED: steps, then cleanup, then mark failed");
            Assert.That(rig.Admin.CallLog, Does.Contain("exec DROP DATABASE \"" + Database + "\""), "RED: cleanup removes the verified creator match");

            List<string[]> columns = rig.Lines.Select(line => line.Split('\t')).ToList();
            Assert.That(columns.Select(c => c[1]).Distinct().ToList(), Is.EqualTo(new List<string> { OperationId.ToString("D") }), "RED: one operation identity on every log line");
            Assert.That(columns.Select(c => c[3]).ToList(), Is.EqualTo(expected), "RED: log steps in order");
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

        [Test]
        [Description("FR-010, FR-011: a failed migration removes the database this attempt created, because its creator record is already written")]
        public void Provision_MigrationFails_RemovesOwnDatabaseAndClearsPointer()
        {
            var rig = new Rig();
            rig.Migrator.RefuseMigrate = true;

            ProvisionResult result = rig.Provisioner.Provision(Request());

            Assert.That(result.IsSuccess, Is.False, "RED: the attempt fails without throwing");
            Assert.That(result.Category, Is.EqualTo(ProvisionCategory.MigrationFailed), "RED: category");
            Assert.That(rig.Order, Does.Contain("write " + Database), "RED: creator record written before the migration");
            Assert.That(rig.Order.IndexOf("write " + Database), Is.LessThan(rig.Order.IndexOf("migrate " + Database)), "RED: record before migrate");
            Assert.That(rig.Order, Does.Contain("exec DROP DATABASE \"" + Database + "\""), "RED: own database removed");
            Assert.That(rig.Catalog.FindByCompanyId(CompanyId).CreatorOperationId, Is.Null, "RED: pointer cleared after verified absence");
        }

        /// <summary>A retry takes the operation identity from the queue; the spare id covers a call that also asks for a company identity.</summary>
        private static void QueueRetry(Rig rig)
        {
            rig.Ids.Enqueue(RetryOperationId);
            rig.Ids.Enqueue(SpareId);
        }

        private static ProvisionRequest Request()
        {
            return new ProvisionRequest("Alder Trading", "alder", "2026-07-01", ValidToken);
        }

        /// <summary>One provisioner with fakes that share a single call log, so tests can assert the order of writes.</summary>
        private sealed class Rig
        {
            public Rig()
            {
                Ids = new Queue<Guid>(new[] { OperationId, CompanyId });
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
                Migrator = new FakeCompanyMigrator(Order);
                State = new FakeDatabaseStateChecker(Order);
                Lines = new List<string>();
                Progress = new FakeProvisionProgress();

                Provisioner = new Provisioner(
                    Catalog,
                    new DatabaseCreator(Admin),
                    Records,
                    Migrator,
                    database => new CompanyProvisioner(Reader, Writer),
                    new FakeProvisionFaultPoints(Order),
                    new ProvisionLog(Lines.Add),
                    Progress,
                    new FakeSessionTokenValidator(ValidToken),
                    State,
                    CatalogName,
                    () => Ids.Dequeue(),
                    MigrationRunner.SupportedSchemaVersion);
            }

            public Queue<Guid> Ids { get; }

            public List<string> Order { get; }

            public FakeCompanyDatabaseReader Reader { get; }

            public FakeCompanyDatabaseWriter Writer { get; }

            public FakeCatalogRepository Catalog { get; }

            public FakeAdminConnection Admin { get; }

            public FakeCreatorRecordStore Records { get; }

            public FakeCompanyMigrator Migrator { get; }

            public FakeDatabaseStateChecker State { get; }

            public List<string> Lines { get; }

            public FakeProvisionProgress Progress { get; }

            public Provisioner Provisioner { get; }
        }
    }
}
