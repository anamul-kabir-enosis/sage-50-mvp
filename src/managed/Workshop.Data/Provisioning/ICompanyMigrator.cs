using Workshop.Data.Connections;

namespace Workshop.Data.Provisioning
{
    /// <summary>Applies the company migration set, including the V002 starter chart, to one new company database.</summary>
    public interface ICompanyMigrator
    {
        void Migrate(DatabaseName database);
    }
}
