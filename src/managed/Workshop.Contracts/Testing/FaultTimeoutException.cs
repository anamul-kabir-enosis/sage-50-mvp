#if WSA_TEST_HOOKS
using System;

namespace Workshop.Contracts.Testing
{
    /// <summary>The timeout that the timeout and hang modes inject.</summary>
    public sealed class FaultTimeoutException : TimeoutException
    {
        public FaultTimeoutException(string message)
            : base(message)
        {
        }
    }
}
#endif
