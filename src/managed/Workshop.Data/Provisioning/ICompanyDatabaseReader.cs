using System;
using System.Collections.Generic;

namespace Workshop.Data.Provisioning
{
    /// <summary>Read-only checks of one company database, used by validation (FR-008).</summary>
    public interface ICompanyDatabaseReader
    {
        /// <summary>The value of schema_info.version, or null when the row is absent.</summary>
        int? ReadSchemaVersion();

        /// <summary>The role codes present in account_mapping.</summary>
        IReadOnlyList<string> ReadRoleCodes();

        /// <summary>The company identity in company_profile, or null when the row is absent.</summary>
        Guid? ReadCompanyIdentity();
    }
}
