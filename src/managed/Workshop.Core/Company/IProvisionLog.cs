using System;

namespace Workshop.Core.Company
{
    /// <summary>One provisioning step event, written to the diagnostic log (FR-013).</summary>
    public sealed class ProvisionLogEvent
    {
        public ProvisionLogEvent(DateTime timestampUtc, Guid operationId, string code, string step, string outcome, ProvisionCategory? category, string leftoverName)
        {
            TimestampUtc = timestampUtc;
            OperationId = operationId;
            Code = code;
            Step = step;
            Outcome = outcome;
            Category = category;
            LeftoverName = leftoverName;
        }

        public DateTime TimestampUtc { get; }

        public Guid OperationId { get; }

        public string Code { get; }

        public string Step { get; }

        public string Outcome { get; }

        public ProvisionCategory? Category { get; }

        public string LeftoverName { get; }
    }

    public interface IProvisionLog
    {
        void Write(ProvisionLogEvent logEvent);
    }
}
