using System.Collections.Generic;
using Workshop.Core.Company;
using Workshop.Data.Connections;
using Workshop.Data.Provisioning;

namespace Workshop.Data.Tests.Provisioning.Fakes
{
    /// <summary>Reports the scripted state of the database after a cleanup attempt.</summary>
    public sealed class FakeDatabaseStateChecker : IDatabaseStateChecker
    {
        public FakeDatabaseStateChecker(List<string> callLog = null)
        {
            CallLog = callLog ?? new List<string>();
        }

        public List<string> CallLog { get; }

        public DatabaseState Next { get; set; } = DatabaseState.Absent;

        public DatabaseState Check(DatabaseName database)
        {
            CallLog.Add("state " + database.Value);
            return Next;
        }
    }
}
