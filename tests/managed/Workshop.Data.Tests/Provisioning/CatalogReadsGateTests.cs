using System;
using System.Linq;
using NUnit.Framework;
using Workshop.Core.Company;
using Workshop.Data.Catalog;
using Workshop.Data.Tests.Provisioning.Fakes;

namespace Workshop.Data.Tests.Provisioning
{
    [TestFixture]
    [Category("Unit")]
    public class CatalogReadsGateTests
    {
        private static readonly Guid Company = new Guid("c3f6c619-76c0-4ce8-ab6c-80052b2fdd22");
        private static readonly Guid Other = new Guid("9d8c7b6a-5f4e-4d3c-8b2a-190807060504");

        [Test]
        [Description("US4-AC8: ListReady without a session token is refused before any read")]
        public void ListReady_WithoutSessionToken_RefusesBeforeRead()
        {
            var catalog = new FakeCatalogRepository();
            var query = new CompanyCatalogQuery(catalog, new FakeSessionTokenValidator("session-token"));

            Assert.Throws<SessionTokenRefusedException>(() => query.ListReady(null));

            Assert.That(catalog.CallLog, Is.Empty, "RED: the catalog was read without a session token");
        }

        [Test]
        [Description("US4-AC9: Find with an invalid session token is refused before any read")]
        public void Find_InvalidSessionToken_RefusesBeforeRead()
        {
            var catalog = new FakeCatalogRepository();
            var query = new CompanyCatalogQuery(catalog, new FakeSessionTokenValidator("session-token"));

            Assert.Throws<SessionTokenRefusedException>(() => query.Find("token-wrong", Company));

            Assert.That(catalog.CallLog, Is.Empty, "RED: the catalog was read with an invalid session token");
        }

        [Test]
        [Description("US4-AC1, FR-016: a valid token lists only the ready companies, once")]
        public void ListReady_ValidToken_ReturnsOnlyReadyRows()
        {
            var catalog = new FakeCatalogRepository();
            catalog.Seed(Row(Company, "ALDER", ProvisionState.Provisioning));
            catalog.Seed(Row(Other, "BIRCH", ProvisionState.Ready));
            var query = new CompanyCatalogQuery(catalog, new FakeSessionTokenValidator("session-token"));

            var listed = query.ListReady("session-token");

            Assert.That(listed.Select(r => r.Code).ToList(), Is.EqualTo(new[] { "BIRCH" }), "RED: listed companies");
            Assert.That(catalog.CallLog, Is.EqualTo(new[] { "list-ready" }), "RED: read count");
        }

        [Test]
        [Description("US4-AC2, FR-016: a valid token finds the identity once and returns its row")]
        public void Find_ValidToken_ReturnsRowOnce()
        {
            var catalog = new FakeCatalogRepository();
            catalog.Seed(Row(Company, "ALDER", ProvisionState.Ready));
            var query = new CompanyCatalogQuery(catalog, new FakeSessionTokenValidator("session-token"));

            CatalogRow found = query.Find("session-token", Company);

            Assert.That(found, Is.Not.Null, "RED: the identity was not found");
            Assert.That(found.Status, Is.EqualTo(ProvisionState.Ready), "RED: status");
            Assert.That(catalog.CallLog, Is.EqualTo(new[] { "find-id " + Company }), "RED: read count");
        }

        private static CatalogRow Row(Guid companyId, string code, ProvisionState status)
        {
            return new CatalogRow
            {
                CompanyId = companyId,
                Code = code,
                DisplayName = "Workshop",
                Status = status,
                DatabaseName = "wsa_c_" + companyId.ToString("N"),
                SchemaVersion = status == ProvisionState.Ready ? (int?)2 : null,
            };
        }
    }
}
