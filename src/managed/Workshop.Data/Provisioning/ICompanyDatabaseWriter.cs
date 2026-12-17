using System;

namespace Workshop.Data.Provisioning
{
    /// <summary>The schema_info row and the profile insert into one company database (FR-007). The account mappings are written by V002, not here (A-6).</summary>
    public interface ICompanyDatabaseWriter
    {
        void InsertProfile(Guid companyId, string code, string displayName, DateTime firstPostingDate);
    }
}
