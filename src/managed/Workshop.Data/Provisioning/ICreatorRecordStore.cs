using System;

namespace Workshop.Data.Provisioning
{
    /// <summary>The database-side creator record, written first in each company database (G-1).</summary>
    public sealed class CreatorRecord
    {
        public Guid CompanyId { get; set; }

        public Guid OperationId { get; set; }

        public string DatabaseName { get; set; }
    }

    /// <summary>Seam for the creator record in a company database (shape only).</summary>
    public interface ICreatorRecordStore
    {
        void Write(CreatorRecord record);

        CreatorRecord Read(string databaseName);
    }
}
