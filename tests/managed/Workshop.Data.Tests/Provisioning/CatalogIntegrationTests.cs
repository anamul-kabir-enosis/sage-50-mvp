using System;
using NUnit.Framework;
using Workshop.Core.Company;
using Workshop.Data.Catalog;
using Workshop.Data.Connections;
using Workshop.Data.Provisioning;
using Workshop.Data.Tests.Migrations.Support;
using Workshop.Data.Tests.Proof;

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
