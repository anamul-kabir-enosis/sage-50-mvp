#if WSA_TEST_HOOKS
using System;
using System.Threading;

namespace Workshop.Contracts.Testing
{
    /// <summary>What a fault point passes to a mode that acts on a database.</summary>
    public sealed class FaultContext
    {
        public FaultContext(string databaseName, Guid operationId, CancellationToken cancellation = default(CancellationToken))
        {
            DatabaseName = databaseName;
            OperationId = operationId;
            Cancellation = cancellation;
        }

        public string DatabaseName { get; }

        public Guid OperationId { get; }

        public CancellationToken Cancellation { get; }
    }
}
#endif
