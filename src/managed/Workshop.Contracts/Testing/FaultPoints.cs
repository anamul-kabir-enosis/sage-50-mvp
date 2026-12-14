#if WSA_TEST_HOOKS
using System.Collections.Generic;
using Workshop.Contracts.Interop;

namespace Workshop.Contracts.Testing
{
    /// <summary>Named fault points that WSA_FAULTS switches on in test builds.</summary>
    public static class FaultPoints
    {
        /// <summary>The error code of an injected fault.</summary>
        public const int InjectedFaultCode = 9001;

        /// <summary>The known fault point names.</summary>
        public static IReadOnlyList<string> Names { get; } = new string[0];

        /// <summary>Where fault log lines go; null writes to Trace.</summary>
        public static IInteropLog Log { get; set; }

        /// <summary>Applies the fault configured for the point, if any.</summary>
        public static void Reach(string point)
        {
        }
    }
}
#endif
