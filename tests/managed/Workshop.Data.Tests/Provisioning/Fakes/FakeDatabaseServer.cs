using System;
using System.Collections.Generic;

namespace Workshop.Data.Tests.Provisioning.Fakes
{
    public sealed class FakeDatabaseServer
    {
        private readonly HashSet<string> _databases = new HashSet<string>(StringComparer.Ordinal);

        public List<string> CallLog { get; } = new List<string>();

        public void Create(string databaseName)
        {
            CallLog.Add("create " + databaseName);
            if (!_databases.Add(databaseName))
            {
                throw new InvalidOperationException("Database already exists: " + databaseName);
            }
        }

        public bool Exists(string databaseName)
        {
            CallLog.Add("exists " + databaseName);
            return _databases.Contains(databaseName);
        }

        public void Drop(string databaseName)
        {
            CallLog.Add("drop " + databaseName);
            _databases.Remove(databaseName);
        }
    }
}
