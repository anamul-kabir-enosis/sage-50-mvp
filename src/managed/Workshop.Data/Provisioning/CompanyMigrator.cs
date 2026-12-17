using System;
using Workshop.Data.Connections;
using Workshop.Data.Migrations;

namespace Workshop.Data.Provisioning
{
    /// <summary>Runs the company migration set (V001 structure, V002 starter chart and V003 creator record) through MigrationRunner.</summary>
    public sealed class CompanyMigrator : ICompanyMigrator
    {
        private readonly ConnectionSettings _settings;

        public CompanyMigrator(ConnectionSettings settings)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        public void Migrate(DatabaseName database)
        {
            using (var connection = NpgsqlConnectionFactory.Open(_settings, database))
            {
                new MigrationRunner().Run(connection, MigrationSet.Company);
            }
        }
    }
}
