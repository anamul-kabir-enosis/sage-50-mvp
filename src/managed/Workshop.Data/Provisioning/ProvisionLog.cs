using System;
using System.Globalization;
using Workshop.Core.Company;

namespace Workshop.Data.Provisioning
{
    /// <summary>FR-013 log sink: one tab-separated line per step event. The sink is supplied by the caller (CC-6).</summary>
    public sealed class ProvisionLog : IProvisionLog
    {
        private const string Absent = "-";
        private readonly Action<string> _sink;

        public ProvisionLog(Action<string> sink)
        {
            _sink = sink ?? throw new ArgumentNullException(nameof(sink));
        }

        public void Write(ProvisionLogEvent logEvent)
        {
            _sink(FormatLine(logEvent));
        }

        public static string FormatLine(ProvisionLogEvent logEvent)
        {
            string category = logEvent.Category.HasValue ? logEvent.Category.Value.ToString() : Absent;
            string leftover = string.IsNullOrEmpty(logEvent.LeftoverName) ? Absent : logEvent.LeftoverName;

            return string.Join("\t", new[]
            {
                logEvent.TimestampUtc.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture),
                logEvent.OperationId.ToString("D", CultureInfo.InvariantCulture),
                logEvent.Code,
                logEvent.Step,
                logEvent.Outcome,
                category,
                leftover,
            });
        }
    }
}
