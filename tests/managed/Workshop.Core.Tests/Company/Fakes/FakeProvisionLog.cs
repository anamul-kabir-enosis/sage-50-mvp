using System.Collections.Generic;
using Workshop.Core.Company;

namespace Workshop.Core.Tests.Company.Fakes
{
    public sealed class FakeProvisionLog : IProvisionLog
    {
        public List<ProvisionLogEvent> Events { get; } = new List<ProvisionLogEvent>();

        public void Write(ProvisionLogEvent logEvent)
        {
            Events.Add(logEvent);
        }
    }
}
