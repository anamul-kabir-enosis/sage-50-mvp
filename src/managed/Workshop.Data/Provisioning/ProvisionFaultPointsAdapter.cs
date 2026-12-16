#if WSA_TEST_HOOKS
using System;
using Workshop.Contracts.Interop;
using Workshop.Core.Company;

namespace Workshop.Data.Provisioning
{
    /// <summary>Binds IProvisionFaultPoints to the test fault points. It names only the two points that Workshop.Contracts defines today; the others await CC-2.</summary>
    public sealed class ProvisionFaultPointsAdapter : IProvisionFaultPoints
    {
        private const string AfterCreateDb = "provision.after_create_db";
        private const string BeforeReady = "provision.before_ready";

        private readonly FaultPoints _faults;

        public ProvisionFaultPointsAdapter(FaultPoints faults)
        {
            _faults = faults ?? throw new ArgumentNullException(nameof(faults));
        }

        public void Reach(string pointName)
        {
            if ((pointName == AfterCreateDb || pointName == BeforeReady) && _faults.Has(pointName))
            {
                throw new InvalidOperationException("Injected failure at " + pointName + ".");
            }
        }
    }
}
#endif
