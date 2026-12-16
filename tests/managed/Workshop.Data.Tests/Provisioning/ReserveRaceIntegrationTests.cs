using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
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
    public class ReserveRaceIntegrationTests
    {
        private static readonly Guid FirstCompany = new Guid("c3f6c619-76c0-4ce8-ab6c-80052b2fdd22");
        private static readonly Guid SecondCompany = new Guid("9d8c7b6a-5f4e-4d3c-8b2a-190807060504");
        private static readonly Guid SeedOperation = new Guid("3c4d5e6f-7081-4c3d-9e4f-5a6b7c8d9e0f");

        [Test]
        [Description("US1-AC6: two reserve requests released together produce one reservation")]
        public void Reserve_TwoRequestsAtBarrier_ProducesOneReservation()
        {
            using (MigratedDatabase catalog = MigratedDatabase.Catalog())
            {
                CatalogRepository repository = Repository(catalog);
                var barrier = new Barrier(2);

                Task<bool> first = Task.Run(() => ReserveAtBarrier(repository, barrier, Row(FirstCompany, "ALDER", SeedOperation), false));
                Task<bool> second = Task.Run(() => ReserveAtBarrier(repository, barrier, Row(SecondCompany, "ALDER", SeedOperation), false));
                Task.WaitAll(first, second);

                Assert.That(new[] { first.Result, second.Result }.Count(won => won), Is.EqualTo(1), "RED: exactly one reservation");
            }
        }

        [Test]
        [Description("US1-AC7: two takeover retries of one failed row released together produce one takeover")]
        public void Takeover_TwoRetriesAtBarrier_ProducesOneTakeover()
        {
            using (MigratedDatabase catalog = MigratedDatabase.Catalog())
            {
                CatalogRepository repository = Repository(catalog);
                Assert.That(repository.Reserve(Row(FirstCompany, "ALDER", SeedOperation), false), Is.True, "RED: seed reserve");
                Assert.That(repository.MarkProvisioning(FirstCompany, SeedOperation), Is.True, "RED: seed provisioning");
                Assert.That(repository.MarkFailed(FirstCompany, SeedOperation, true), Is.True, "RED: seed failed");

                var barrier = new Barrier(2);
                var retryOne = new Guid("1a2b3c4d-5e6f-4a1b-9c2d-3e4f5a6b7c8d");
                var retryTwo = new Guid("0f1e2d3c-4b5a-4978-8695-a4b3c2d1e0f1");
                Task<bool> first = Task.Run(() => ReserveAtBarrier(repository, barrier, Row(FirstCompany, "ALDER", retryOne), true));
                Task<bool> second = Task.Run(() => ReserveAtBarrier(repository, barrier, Row(FirstCompany, "ALDER", retryTwo), true));
                Task.WaitAll(first, second);

                Assert.That(new[] { first.Result, second.Result }.Count(won => won), Is.EqualTo(1), "RED: exactly one takeover");
            }
        }

        // The barrier is a test-side wrapper that releases both requests together before each Reserve call.
        private static bool ReserveAtBarrier(CatalogRepository repository, Barrier barrier, CatalogRow row, bool takeover)
        {
            barrier.SignalAndWait();
            return repository.Reserve(row, takeover);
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
