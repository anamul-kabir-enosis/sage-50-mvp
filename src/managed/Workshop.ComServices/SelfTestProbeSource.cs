#if DEBUG
using System.Collections.Generic;

namespace Workshop.ComServices
{
    // Fixed values that the Debug COM self-test reads back through the COM boundary.
    internal sealed class SelfTestProbeSource : ISessionStatusProvider
    {
        public SessionState State => SessionState.Ready;

        public ActiveCompany ActiveCompany => new ActiveCompany("ALDER", "Alder Workshop");

        public string SessionId => "TOKEN-ALDER-001";

        public IReadOnlyList<string> Companies => new[] { "ALDER", "BIRCH" };
    }
}
#endif
