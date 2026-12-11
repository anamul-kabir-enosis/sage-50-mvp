using System;

namespace Workshop.Contracts.Interop
{
    /// <summary>Arguments the shell passes when it opens a view.</summary>
    public sealed class ViewArguments
    {
        public ViewArguments(Guid sessionToken, Guid? invoiceKey)
        {
            SessionToken = sessionToken;
            InvoiceKey = invoiceKey;
        }

        public Guid SessionToken { get; }

        public Guid? InvoiceKey { get; }
    }
}
