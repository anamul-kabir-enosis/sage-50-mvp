using System.Collections.Generic;
using Workshop.Core.Company;

namespace Workshop.Data.Tests.Provisioning.Fakes
{
    public sealed class FakeProvisionProgress : IProvisionProgress
    {
        public List<string> Steps { get; } = new List<string>();

        public void Report(string step)
        {
            Steps.Add(step);
        }
    }
}
