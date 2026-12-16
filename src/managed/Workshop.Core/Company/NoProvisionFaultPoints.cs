namespace Workshop.Core.Company
{
    /// <summary>Release binding of the fault points. It holds no point name and never fails.</summary>
    public sealed class NoProvisionFaultPoints : IProvisionFaultPoints
    {
        public void Reach(string pointName)
        {
        }
    }
}
