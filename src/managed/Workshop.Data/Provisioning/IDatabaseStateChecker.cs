using Workshop.Core.Company;
using Workshop.Data.Connections;

namespace Workshop.Data.Provisioning
{
    /// <summary>Reports whether a company database exists on the server after a cleanup attempt (FR-011).</summary>
    public interface IDatabaseStateChecker
    {
        DatabaseState Check(DatabaseName database);
    }
}
