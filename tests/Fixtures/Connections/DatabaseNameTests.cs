using NUnit.Framework;
using Workshop.Data.Connections;

namespace Workshop.Data.Tests.Connections
{
    [TestFixture]
    [Category("Unit")]
    public class DatabaseNameTests
    {
        [Test]
        [Description("US4-AC1")]
        public void Create_WsaCatalog_ReturnsValue()
        {
            var name = DatabaseName.Create("wsa_catalog");
            Assert.That(name.Value, Is.EqualTo("wsa_catalog"));
            Assert.That(name.QuotedIdentifier(), Is.EqualTo("\"wsa_catalog\""));
        }

        [Test]
        [Description("US4-AC2")]
        public void Create_NameWithSemicolonAndSpaces_IsRejectedNamingCharacter()
        {
            var ex = Assert.Throws<System.ArgumentException>(() => DatabaseName.Create("wsa;x y"));
            Assert.That(ex.Message, Does.Contain(";"));
            Assert.That(ex.Message, Does.Contain("a-z"));
        }

        [Test]
        [Description("US4-AC3")]
        public void Create_EmptyName_IsRejectedStatingFormAndLength()
        {
            var ex = Assert.Throws<System.ArgumentException>(() => DatabaseName.Create(string.Empty));
            Assert.That(ex.Message, Does.Contain("a-z").And.Contain("63"));
        }

        [Test]
        [Description("US4-AC5")]
        public void Create_64Characters_IsRejectedAnd63Accepted()
        {
            Assert.That(DatabaseName.Create(new string('a', 63)).Value.Length, Is.EqualTo(63));
            var ex = Assert.Throws<System.ArgumentException>(() => DatabaseName.Create(new string('a', 64)));
            Assert.That(ex.Message, Does.Contain("63"));
        }
    }
}
