using NUnit.Framework;
using Workshop.Data.Connections;

namespace Workshop.Data.Tests.Migrations
{
    [TestFixture]
    [Category("Unit")]
    public class EmbeddedMigrationsTests
    {
        private const string ResourceName = "Workshop.Data.Migrations.MigrationScripts.resources";

        [Test]
        [Description("US3-AC3")]
        public void Assembly_ShippedLibrary_CarriesMigrationResource()
        {
            var names = typeof(DatabaseName).Assembly.GetManifestResourceNames();

            Assert.That(names, Does.Contain(ResourceName), "RED: Workshop.Data carries no embedded migration scripts");
        }
    }
}
