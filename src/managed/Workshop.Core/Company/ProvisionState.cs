namespace Workshop.Core.Company
{
    /// <summary>Row state of a company code in the catalog (Definitions transition table).</summary>
    public enum ProvisionState
    {
        Reserved,
        Provisioning,
        Ready,
        Failed,
    }

    public static class ProvisionStateRules
    {
        /// <summary>Returns true when the Definitions table allows the row to move from one state to another.</summary>
        public static bool CanTransition(ProvisionState from, ProvisionState to, bool creatorPointerSet)
        {
            switch (from)
            {
                case ProvisionState.Reserved:
                    return to == ProvisionState.Provisioning || to == ProvisionState.Failed;
                case ProvisionState.Provisioning:
                    return to == ProvisionState.Ready || to == ProvisionState.Failed;
                case ProvisionState.Failed:
                    return to == ProvisionState.Reserved && !creatorPointerSet;
                default:
                    return false;
            }
        }
    }
}
