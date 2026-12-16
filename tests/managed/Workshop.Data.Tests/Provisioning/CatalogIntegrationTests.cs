using System;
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
    public class CatalogIntegrationTests
    {
        private static readonly Guid FirstCompany = new Guid("c3f6c619-76c0-4ce8-ab6c-80052b2fdd22");
        private static readonly Guid SecondCompany = new Guid("9d8c7b6a-5f4e-4d3c-8b2a-190807060504");
        private static readonly Guid FirstOperation = new Guid("3c4d5e6f-7081-4c3d-9e4f-5a6b7c8d9e0f");
        private static readonly Guid SecondOperation = new Guid("1a2b3c4d-5e6f-4a1b-9c2d-3e4f5a6b7c8d");

        [Test]
        [Description("US1-AC3: a code in use in any letter case rejects the second request")]
        public void Reserve_CodeInUseInAnyCase_RejectsSecondRequest()
        {
            using (MigratedDatabase catalog = MigratedDatabase.Catalog())
            {
                CatalogRepository repository = Repository(catalog);

                Assert.That(repository.Reserve(Row(FirstCompany, "ALDER", FirstOperation), false), Is.True, "RED: first reserve");
                Assert.That(repository.Reserve(Row(SecondCompany, "alder", SecondOperation), false), Is.False, "RED: second reserve in other case");
            }
        }

        [Test]
        [Description("US1-AC4: a provisioning row rejects the second request")]
        public void Reserve_ProvisioningRow_RejectsSecondRequest()
        {
            using (MigratedDatabase catalog = MigratedDatabase.Catalog())
            {
                CatalogRepository repository = Repository(catalog);
                Assert.That(repository.Reserve(Row(FirstCompany, "ALDER", FirstOperation), false), Is.True, "RED: first reserve");
                Assert.That(repository.MarkProvisioning(FirstCompany, FirstOperation), Is.True, "RED: mark provisioning");

                Assert.That(repository.Reserve(Row(SecondCompany, "ALDER", SecondOperation), false), Is.False, "RED: insert over provisioning row");
                Assert.That(repository.Reserve(Row(FirstCompany, "ALDER", SecondOperation), true), Is.False, "RED: takeover of provisioning row");
            }
        }

        [Test]
        [Description("US1-AC5: a reserved row rejects the second request, including a takeover attempt")]
        public void Reserve_ReservedRow_RejectsSecondRequest()
        {
            using (MigratedDatabase catalog = MigratedDatabase.Catalog())
            {
                CatalogRepository repository = Repository(catalog);
                Assert.That(repository.Reserve(Row(FirstCompany, "ALDER", FirstOperation), false), Is.True, "RED: first reserve");

                Assert.That(repository.Reserve(Row(SecondCompany, "ALDER", SecondOperation), false), Is.False, "RED: insert over reserved row");
                Assert.That(repository.Reserve(Row(FirstCompany, "ALDER", SecondOperation), true), Is.False, "RED: takeover of reserved row");
            }
        }

        [Test]
        [Description("US4-AC1: a company in the provisioning state is not listed for the chooser")]
        public void ListReady_ProvisioningCompany_IsNotListed()
        {
            using (MigratedDatabase catalog = MigratedDatabase.Catalog())
            {
                CatalogRepository repository = Repository(catalog);
                Assert.That(repository.Reserve(Row(FirstCompany, "ALDER", FirstOperation), false), Is.True, "RED: reserve");
                Assert.That(repository.MarkProvisioning(FirstCompany, FirstOperation), Is.True, "RED: mark provisioning");

                Assert.That(Reads(catalog).ListReady(Token).Select(r => r.Code), Does.Not.Contain("ALDER"), "RED: provisioning company listed");
            }
        }

        [Test]
        [Description("US4-AC2: a ready company is found with its database name, status ready and schema version 2")]
        public void Find_ReadyCompany_ReturnsDatabaseNameStatusAndSchemaVersion()
        {
            using (MigratedDatabase catalog = MigratedDatabase.Catalog())
            {
                CatalogRepository repository = Repository(catalog);
                Assert.That(repository.Reserve(Row(FirstCompany, "ALDER", FirstOperation), false), Is.True, "RED: reserve");
                Assert.That(repository.MarkProvisioning(FirstCompany, FirstOperation), Is.True, "RED: mark provisioning");
                Assert.That(repository.MarkReady(FirstCompany, FirstOperation, ProvisioningSchema.RequiredVersion), Is.True, "RED: mark ready");

                CatalogRow found = Reads(catalog).Find(Token, FirstCompany);

                Assert.That(found, Is.Not.Null, "RED: company not found");
                Assert.That(found.DatabaseName, Is.EqualTo(Provisioner.CompanyDatabaseFor(FirstCompany).Value), "RED: database name");
                Assert.That(found.Status, Is.EqualTo(ProvisionState.Ready), "RED: status");
                Assert.That(found.SchemaVersion, Is.EqualTo(ProvisioningSchema.RequiredVersion), "RED: schema version");
            }
        }

        [Test]
        [Description("US4-AC3: a failed company is found with status failed and is not listed as ready")]
        public void Find_FailedCompany_ReturnsFailedStatusNotListed()
        {
            using (MigratedDatabase catalog = MigratedDatabase.Catalog())
            {
                CatalogRepository repository = Repository(catalog);
                Assert.That(repository.Reserve(Row(FirstCompany, "ALDER", FirstOperation), false), Is.True, "RED: reserve");
                Assert.That(repository.MarkProvisioning(FirstCompany, FirstOperation), Is.True, "RED: mark provisioning");
                Assert.That(repository.MarkFailed(FirstCompany, FirstOperation, false), Is.True, "RED: mark failed");

                Assert.That(Reads(catalog).Find(Token, FirstCompany).Status, Is.EqualTo(ProvisionState.Failed), "RED: status");
                Assert.That(Reads(catalog).ListReady(Token).Select(r => r.Code), Does.Not.Contain("ALDER"), "RED: failed company listed as ready");
            }
        }

        [Test]
        [Description("US4-AC4: a failure before ready leaves the open company unchanged and lists no ALDER as ready")]
        public void Provision_FailureBeforeReady_LeavesOpenCompanyUnchanged()
        {
            using (MigratedDatabase catalog = MigratedDatabase.Catalog())
            {
                ConnectionSettings settings = ProofEnvironment.Provisioner();
                var catalogName = DatabaseName.Create(catalog.Name);
                ProvisionResult open = ProvisionWith(settings, catalogName, new NoProvisionFaultPoints(), "Birch Workshop", "BIRCH");
                try
                {
                    Assert.That(open.IsSuccess, Is.True, "RED: open company: " + open.Message);
                    Guid openCompany = open.CompanyId.Value;
                    CatalogRow before = Reads(catalog).Find(Token, openCompany);

                    ProvisionResult failed = ProvisionWith(settings, catalogName, new FailAt("provision.before_ready"), "Alder Workshop", "ALDER");

                    Assert.That(failed.IsSuccess, Is.False, "RED: the failure point did not stop creation");
                    CatalogRow after = Reads(catalog).Find(Token, openCompany);
                    Assert.That(after.Status, Is.EqualTo(ProvisionState.Ready), "RED: open company status changed");
                    Assert.That(after.DatabaseName, Is.EqualTo(before.DatabaseName), "RED: open company database changed");
                    Assert.That(Reads(catalog).ListReady(Token).Select(r => r.Code), Does.Not.Contain("ALDER"), "RED: ALDER listed as ready");
                }
                finally
                {
                    DropCompany(settings, open);
                }
            }
        }

        [Test]
        [Description("US4-AC5: the chooser lists no company when no company is ready")]
        public void ListReady_NoReadyCompany_ReturnsEmptyList()
        {
            using (MigratedDatabase catalog = MigratedDatabase.Catalog())
            {
                Assert.That(Reads(catalog).ListReady(Token), Is.Empty, "RED: a company is listed");
            }
        }

        [Test]
        [Description("US4-AC6: a lookup for an identity that no company has finds nothing")]
        public void Find_UnknownIdentity_ReturnsNotFound()
        {
            using (MigratedDatabase catalog = MigratedDatabase.Catalog())
            {
                Assert.That(Reads(catalog).Find(Token, Guid.NewGuid()), Is.Null, "RED: an unknown identity was found");
            }
        }

        [Test]
        [Description("US4-AC7: a request for the code of the open company is rejected and the open company is unchanged")]
        public void Provision_CodeOfOpenCompany_RejectedAndSnapshotUnchanged()
        {
            using (MigratedDatabase catalog = MigratedDatabase.Catalog())
            {
                ConnectionSettings settings = ProofEnvironment.Provisioner();
                var catalogName = DatabaseName.Create(catalog.Name);
                ProvisionResult open = ProvisionWith(settings, catalogName, new NoProvisionFaultPoints(), "Birch Workshop", "BIRCH");
                try
                {
                    Assert.That(open.IsSuccess, Is.True, "RED: open company: " + open.Message);
                    Guid openCompany = open.CompanyId.Value;
                    CatalogRow before = Reads(catalog).Find(Token, openCompany);
                    string profileBefore = ReadProfileName(settings, openCompany);

                    ProvisionResult rejected = ProvisionWith(settings, catalogName, new NoProvisionFaultPoints(), "Birch Again", "BIRCH");

                    Assert.That(rejected.IsSuccess, Is.False, "RED: a second request for an open code was accepted");
                    Assert.That(rejected.Category, Is.EqualTo(ProvisionCategory.CodeInUse), "RED: category");
                    Assert.That(rejected.Message, Does.Contain("BIRCH"), "RED: message does not name the code");

                    CatalogRow after = Reads(catalog).Find(Token, openCompany);
                    Assert.That(after.Status, Is.EqualTo(before.Status), "RED: status changed");
                    Assert.That(after.DisplayName, Is.EqualTo(before.DisplayName), "RED: catalog name changed");
                    Assert.That(after.DatabaseName, Is.EqualTo(before.DatabaseName), "RED: database changed");
                    Assert.That(ReadProfileName(settings, openCompany), Is.EqualTo(profileBefore), "RED: company profile changed");
                }
                finally
                {
                    DropCompany(settings, open);
                }
            }
        }

        private const string Token = "session-token";

        private static CompanyCatalogQuery Reads(MigratedDatabase catalog)
        {
            return new CompanyCatalogQuery(
                new CatalogRepository(ProofEnvironment.Provisioner(), DatabaseName.Create(catalog.Name)),
                new FakeSessionTokenValidator(Token));
        }

        private static ProvisionResult ProvisionWith(ConnectionSettings settings, DatabaseName catalogName, IProvisionFaultPoints faults, string displayName, string code)
        {
            return Provisioner.Create(settings, catalogName, faults, new ProvisionLog(line => { }), new FakeProvisionProgress(), new FakeSessionTokenValidator(Token))
                .Provision(new ProvisionRequest(displayName, code, "2026-01-01", Token));
        }

        private static string ReadProfileName(ConnectionSettings settings, Guid companyId)
        {
            using (NpgsqlConnection connection = NpgsqlConnectionFactory.Open(settings, Provisioner.CompanyDatabaseFor(companyId)))
            using (var command = new NpgsqlCommand("SELECT display_name FROM company_profile", connection))
            {
                return (string)command.ExecuteScalar();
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

        private sealed class FailAt : IProvisionFaultPoints
        {
            private readonly string _point;

            public FailAt(string point)
            {
                _point = point;
            }

            public void Reach(string pointName)
            {
                if (pointName == _point)
                {
                    throw new InvalidOperationException("injected failure at " + pointName);
                }
            }
        }

        private static CatalogRepository Repository(MigratedDatabase catalog)
        {
            return new CatalogRepository(ProofEnvironment.Provisioner(), DatabaseName.Create(catalog.Name));
        }

        private static CatalogRow Row(Guid companyId, string code, Guid operationId)
        {
            return new CatalogRow
            {
                CompanyId = companyId,
                Code = code,
                DisplayName = "Alder Workshop",
                FirstPostingDate = new DateTime(2026, 7, 1),
                Status = ProvisionState.Reserved,
                CreatorOperationId = operationId,
                DatabaseName = Provisioner.CompanyDatabaseFor(companyId).Value,
            };
        }
    }
}
