using Npgsql;
using NUnit.Framework;
using Workshop.Data.Migrations;
using Workshop.Data.Tests.Migrations.Support;

namespace Workshop.Data.Tests.Migrations
{
    [TestFixture]
    [Category("Integration")]
    public class AppRoleMigrationTests
    {
        [Test]
        [Description("US1-AC1")]
        public void Migration_AppRoleWithCreateGrant_ReachesCurrentVersion()
        {
            using (var catalog = MigratedDatabase.Empty())
            using (var company = MigratedDatabase.Empty())
            {
                var runner = new MigrationRunner();

                Assert.That(runner.Run(catalog.OpenAsAppRole(), MigrationSet.Catalog), Is.EqualTo(new[] { 1, 2 }));
                var app = company.OpenAsAppRole();
                Assert.That(runner.Run(app, MigrationSet.Company), Is.EqualTo(new[] { 1, 2, 3 }));

                // The app role owns the tables it made, so the history is read on its connection.
                using (var command = new NpgsqlCommand("SELECT max(version) FROM schema_migrations", app))
                {
                    Assert.That(command.ExecuteScalar(), Is.EqualTo(MigrationRunner.SupportedSchemaVersion));
                }
            }
        }
    }
}
