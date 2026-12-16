using System;
using System.Collections.Generic;
using Workshop.Data.Provisioning;

namespace Workshop.Data.Tests.Provisioning.Fakes
{
    /// <summary>Records profile inserts. With Refuse set, the insert throws as a refused statement would.</summary>
    public sealed class FakeCompanyDatabaseWriter : ICompanyDatabaseWriter
    {
        public FakeCompanyDatabaseWriter(List<string> callLog = null)
        {
            CallLog = callLog ?? new List<string>();
        }

        public List<string> CallLog { get; }

        public bool Refuse { get; set; }

        public List<ProfileInsert> Inserts { get; } = new List<ProfileInsert>();

        public void InsertProfile(Guid companyId, string code, string displayName, DateTime firstPostingDate)
        {
            CallLog.Add("write-profile " + code);
            if (Refuse)
            {
                throw new InvalidOperationException("Injected refusal of the profile insert");
            }

            Inserts.Add(new ProfileInsert(companyId, code, displayName, firstPostingDate));
        }

        public sealed class ProfileInsert
        {
            public ProfileInsert(Guid companyId, string code, string displayName, DateTime firstPostingDate)
            {
                CompanyId = companyId;
                Code = code;
                DisplayName = displayName;
                FirstPostingDate = firstPostingDate;
            }

            public Guid CompanyId { get; }

            public string Code { get; }

            public string DisplayName { get; }

            public DateTime FirstPostingDate { get; }
        }
    }
}
