using System.Collections;
using System.IO;
using System.Linq;
using System.Resources;
using NUnit.Framework;
using Workshop.Data.Connections;
using Workshop.Data.Tests.Migrations.Support;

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
            var assembly = typeof(DatabaseName).Assembly;
            var names = assembly.GetManifestResourceNames();
            Assert.That(names, Does.Contain(ResourceName), "RED: Workshop.Data carries no embedded migration scripts");
            Assert.That(names, Has.None.Contains("reference_workflow"));

            var files = new[] { "catalog", "company" }.SelectMany(set => Directory
                .GetFiles(RepositoryFiles.Path("db/" + set))
                .Select(file => set + "__" + Path.GetFileNameWithoutExtension(file)));
            using (var reader = new ResourceReader(assembly.GetManifestResourceStream(ResourceName)))
            {
                var scripts = reader.Cast<DictionaryEntry>().Select(entry => (string)entry.Key).ToList();

                Assert.That(scripts, Is.EquivalentTo(files));
            }
        }
    }
}
