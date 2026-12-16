using System;
using System.Collections.Generic;
using Workshop.Core.Company;

namespace Workshop.Core.Tests.Company.Fakes
{
    public sealed class FakeProvisionFaultPoints : IProvisionFaultPoints
    {
        private string _failAt;

        public List<string> Reached { get; } = new List<string>();

        public void FailAt(string pointName)
        {
            _failAt = pointName;
        }

        public void Reach(string pointName)
        {
            Reached.Add(pointName);
            if (string.Equals(pointName, _failAt, StringComparison.Ordinal))
            {
                throw new InvalidOperationException("Injected failure at " + pointName);
            }
        }
    }
}
