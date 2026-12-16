using NUnit.Framework;
using Workshop.Core.Company;

namespace Workshop.Core.Tests.Company
{
    [TestFixture]
    [Category("Unit")]
    public class ProvisionResultMappingTests
    {
        [TestCase(ProvisionCategory.InvalidInput, 1)]
        [TestCase(ProvisionCategory.CodeInUse, 2)]
        [TestCase(ProvisionCategory.DatabaseCreationFailed, 3)]
        [TestCase(ProvisionCategory.MigrationFailed, 4)]
        [TestCase(ProvisionCategory.ValidationFailed, 5)]
        [Description("PO-13: interim cover for CC-4, stable bridge codes per category")]
        public void Category_EachValue_HasStableBridgeCode(ProvisionCategory category, int expectedCode)
        {
            Assert.That(ProvisionResultMapping.BridgeCode(category), Is.EqualTo(expectedCode));
        }
    }
}
