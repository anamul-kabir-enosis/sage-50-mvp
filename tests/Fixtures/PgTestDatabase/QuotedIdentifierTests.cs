using NUnit.Framework;
using Workshop.Data.Connections;

namespace Workshop.Data.Tests.Fixtures
{
    [TestFixture]
    [Category("Unit")]
    public class QuotedIdentifierTests
    {
        [Test]
        [Description("US4-AC4")]
        public void Quote_WsaCAlder_IsDoubleQuotedAndStatementsHaveNoOtherSplicedText()
        {
            var name = DatabaseName.Create("wsa_c_alder");

            Assert.That(name.QuotedIdentifier(), Is.EqualTo("\"wsa_c_alder\""));
            Assert.That(DbStatements.CreateDatabase(name), Is.EqualTo("CREATE DATABASE \"wsa_c_alder\""));
            Assert.That(DbStatements.DropDatabase(name), Is.EqualTo("DROP DATABASE \"wsa_c_alder\""));
        }
    }
}
