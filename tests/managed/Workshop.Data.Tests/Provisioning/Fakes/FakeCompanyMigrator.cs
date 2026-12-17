using System.Collections.Generic;
using Workshop.Data.Connections;
using Workshop.Data.Provisioning;

namespace Workshop.Data.Tests.Provisioning.Fakes
{
    public sealed class FakeCompanyMigrator : ICompanyMigrator
    {
        public FakeCompanyMigrator(List<string> callLog = null)
        {
            CallLog = callLog ?? new List<string>();
        }

        public List<string> CallLog { get; }

        /// <summary>When set, Migrate refuses as a failing migration script would.</summary>
        public bool RefuseMigrate { get; set; }

        public void Migrate(DatabaseName database)
        {
            CallLog.Add("migrate " + database.Value);
            if (RefuseMigrate)
            {
                throw new System.InvalidOperationException("The migration failed.");
            }
        }
    }
}
