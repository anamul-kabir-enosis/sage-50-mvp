using System;

namespace Workshop.Core.Company
{
    /// <summary>Provisioning options. StepTimeout bounds each step and each database state check (A-1).</summary>
    public sealed class ProvisionOptions
    {
        public TimeSpan StepTimeout { get; set; } = TimeSpan.FromSeconds(30);
    }
}
