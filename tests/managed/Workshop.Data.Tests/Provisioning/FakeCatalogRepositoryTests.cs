using System;
using NUnit.Framework;
using Workshop.Core.Company;
using Workshop.Data.Catalog;
using Workshop.Data.Tests.Provisioning.Fakes;

namespace Workshop.Data.Tests.Provisioning
{
    [TestFixture]
    [Category("Unit")]
    public class FakeCatalogRepositoryTests
    {
        private static readonly Guid CompanyId = new Guid("c3f6c619-76c0-4ce8-ab6c-80052b2fdd22");
        private static readonly Guid OperationId = new Guid("3f2c9a1e-5b7d-4e8f-9a0b-1c2d3e4f5a6b");
        private static readonly Guid OtherOperationId = new Guid("9d1e2f3a-4b5c-4d6e-8f70-1a2b3c4d5e6f");

        [Test]
        [Description("FR-019: a verified absent leftover clears the pointer of the failed row and keeps the row failed")]
        public void ClearPointer_FailedRowWithMatchingOperation_ClearsPointerKeepsFailed()
        {
            var catalog = new FakeCatalogRepository();
            catalog.Seed(FailedRow(OperationId));

            bool cleared = catalog.ClearPointer(CompanyId, OperationId);

            CatalogRow row = catalog.FindByCompanyId(CompanyId);
            Assert.That(cleared, Is.True, "RED: pointer cleared");
            Assert.That(row.CreatorOperationId, Is.Null, "RED: pointer is null");
            Assert.That(row.Status, Is.EqualTo(ProvisionState.Failed), "RED: status stays failed");
            Assert.That(row.DatabaseName, Is.EqualTo("wsa_c_c3f6c61976c04ce8ab6c80052b2fdd22"), "RED: database name kept");
        }

        [Test]
        [Description("A pointer clear for another operation changes nothing")]
        public void ClearPointer_OtherOperation_ChangesNothing()
        {
            var catalog = new FakeCatalogRepository();
            catalog.Seed(FailedRow(OperationId));

            bool cleared = catalog.ClearPointer(CompanyId, OtherOperationId);

            Assert.That(cleared, Is.False, "RED: refused for another operation");
            Assert.That(catalog.FindByCompanyId(CompanyId).CreatorOperationId, Is.EqualTo(OperationId), "RED: pointer kept");
        }

        [Test]
        [Description("A pointer clear is only for a failed row")]
        public void ClearPointer_RowNotFailed_ChangesNothing()
        {
            var catalog = new FakeCatalogRepository();
            CatalogRow row = FailedRow(OperationId);
            row.Status = ProvisionState.Provisioning;
            catalog.Seed(row);

            bool cleared = catalog.ClearPointer(CompanyId, OperationId);

            Assert.That(cleared, Is.False, "RED: refused for a provisioning row");
            Assert.That(catalog.FindByCompanyId(CompanyId).CreatorOperationId, Is.EqualTo(OperationId), "RED: pointer kept");
        }

        private static CatalogRow FailedRow(Guid pointer)
        {
            return new CatalogRow
            {
                CompanyId = CompanyId,
                Code = "ALDER",
                DisplayName = "Alder Trading",
                FirstPostingDate = new DateTime(2026, 7, 1),
                Status = ProvisionState.Failed,
                CreatorOperationId = pointer,
                DatabaseName = "wsa_c_c3f6c61976c04ce8ab6c80052b2fdd22",
            };
        }
    }
}
