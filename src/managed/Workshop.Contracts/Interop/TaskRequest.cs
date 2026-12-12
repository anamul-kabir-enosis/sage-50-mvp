using System;

namespace Workshop.Contracts.Interop
{
    /// <summary>A request from a managed view to run a native task.</summary>
    public sealed class TaskRequest
    {
        public TaskRequest(TaskId task, Guid sessionToken, Guid? invoiceKey)
        {
            Task = task;
            SessionToken = sessionToken;
            InvoiceKey = invoiceKey;
        }

        public TaskId Task { get; }

        public Guid SessionToken { get; }

        public Guid? InvoiceKey { get; }
    }
}
