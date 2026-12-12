using System;

namespace Workshop.Contracts.Interop
{
    /// <summary>A failure that carries the code of the other side of the boundary.</summary>
    public sealed class InteropException : Exception
    {
        public InteropException(int code, string message)
            : base(message)
        {
            Code = code;
        }

        public int Code { get; }
    }
}
