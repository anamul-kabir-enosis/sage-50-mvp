using System;
using System.Collections.Generic;
using Workshop.Data.Provisioning;

namespace Workshop.Data.Tests.Provisioning.Fakes
{
    /// <summary>Stands for one company database: schema version, role codes present and company identity.</summary>
    public sealed class FakeCompanyDatabaseReader : ICompanyDatabaseReader
    {
        public FakeCompanyDatabaseReader(List<string> callLog = null)
        {
            CallLog = callLog ?? new List<string>();
        }

        public List<string> CallLog { get; }

        public int? SchemaVersion { get; set; }

        public List<string> RoleCodes { get; set; } = new List<string>();

        public Guid? CompanyIdentity { get; set; }

        public int? ReadSchemaVersion()
        {
            CallLog.Add("read-schema");
            return SchemaVersion;
        }

        public IReadOnlyList<string> ReadRoleCodes()
        {
            CallLog.Add("read-roles");
            return new List<string>(RoleCodes);
        }

        public Guid? ReadCompanyIdentity()
        {
            CallLog.Add("read-identity");
            return CompanyIdentity;
        }
    }
}
