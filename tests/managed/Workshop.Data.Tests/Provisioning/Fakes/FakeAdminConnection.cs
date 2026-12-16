using System;
using System.Collections.Generic;
using Workshop.Data.Provisioning;

namespace Workshop.Data.Tests.Provisioning.Fakes
{
    /// <summary>An admin connection that records each statement; it refuses statements while a transaction is open, and statements that start with RefusedPrefix.</summary>
    public sealed class FakeAdminConnection : IAdminConnection
    {
        public FakeAdminConnection(List<string> callLog = null)
        {
            CallLog = callLog ?? new List<string>();
        }

        public List<string> CallLog { get; }

        public bool InTransaction { get; set; }

        public string RefusedPrefix { get; set; }

        public void Execute(string commandText)
        {
            if (InTransaction)
            {
                throw new InvalidOperationException("Statement run inside a transaction: " + commandText);
            }

            if (RefusedPrefix != null && commandText.StartsWith(RefusedPrefix, StringComparison.Ordinal))
            {
                throw new InvalidOperationException("The server refused the statement.");
            }

            CallLog.Add("exec " + commandText);
        }
    }
}
