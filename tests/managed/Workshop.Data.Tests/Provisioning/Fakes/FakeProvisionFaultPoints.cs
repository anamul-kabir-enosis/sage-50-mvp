using System.Collections.Generic;
using Workshop.Core.Company;

namespace Workshop.Data.Tests.Provisioning.Fakes
{
    public sealed class FakeProvisionFaultPoints : IProvisionFaultPoints
    {
        public FakeProvisionFaultPoints(List<string> callLog = null)
        {
            CallLog = callLog ?? new List<string>();
        }

        public List<string> CallLog { get; }

        public void Reach(string pointName)
        {
            CallLog.Add("hook " + pointName);
        }
    }
}
