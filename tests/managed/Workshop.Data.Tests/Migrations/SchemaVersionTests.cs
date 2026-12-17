using System;
using NUnit.Framework;
using Workshop.Data.Migrations;
using Workshop.Data.Tests.Migrations.Support;

namespace Workshop.Data.Tests.Migrations
{
    [TestFixture]
    [Category("Unit")]
    public class SchemaVersionTests
    {
        [Test]
        [Description("US1-AC6")]
        public void SupportedSchemaVersion_NativeAndManaged_AreBothThree()
        {
            var native = SchemaVersionHeader.ReadNativeVersion();

            SchemaVersionHeader.AssertVersionsAgree(MigrationRunner.SupportedSchemaVersion, native);
            Assert.That(native, Is.EqualTo(3));
        }

        [Test]
        [Description("US1-AC13")]
        public void AssertVersionsAgree_ManagedTwoNativeThree_FailsNamingBoth()
        {
            var failure = Assert.Throws<InvalidOperationException>(() => SchemaVersionHeader.AssertVersionsAgree(2, 3));

            Assert.That(failure.Message, Does.Contain("managed 2").And.Contain("native 3"));
        }
    }
}
