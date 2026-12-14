using System;

namespace Workshop.Acceptance.Harness
{
    /// <summary>A harness wait that ran out, or a harness request that cannot be carried out.</summary>
    public sealed class HarnessException : Exception
    {
        /// <summary>Creates the exception with its message.</summary>
        public HarnessException(string message)
            : base(message)
        {
        }

        /// <summary>Creates the exception with its message and cause.</summary>
        public HarnessException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }
}
