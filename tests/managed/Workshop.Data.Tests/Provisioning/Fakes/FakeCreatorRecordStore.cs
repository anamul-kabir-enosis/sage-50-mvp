using System.Collections.Generic;
using Workshop.Data.Provisioning;

namespace Workshop.Data.Tests.Provisioning.Fakes
{
    public sealed class FakeCreatorRecordStore : ICreatorRecordStore
    {
        private readonly Dictionary<string, CreatorRecord> _records = new Dictionary<string, CreatorRecord>();

        public FakeCreatorRecordStore(List<string> callLog = null)
        {
            CallLog = callLog ?? new List<string>();
        }

        public List<string> CallLog { get; }

        public void Write(CreatorRecord record)
        {
            CallLog.Add("write " + record.DatabaseName);
            _records[record.DatabaseName] = record;
        }

        public CreatorRecord Read(string databaseName)
        {
            CallLog.Add("read " + databaseName);
            CreatorRecord record;
            return _records.TryGetValue(databaseName, out record) ? record : null;
        }
    }
}
