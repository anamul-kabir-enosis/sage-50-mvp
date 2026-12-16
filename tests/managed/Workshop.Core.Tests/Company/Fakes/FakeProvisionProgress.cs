using System.Collections.Generic;
using Workshop.Core.Company;

namespace Workshop.Core.Tests.Company.Fakes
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
