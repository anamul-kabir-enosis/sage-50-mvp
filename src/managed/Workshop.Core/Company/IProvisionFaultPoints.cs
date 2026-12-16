namespace Workshop.Core.Company
{
    /// <summary>A fault point is reached by name. Release binds NoProvisionFaultPoints (FR-017).</summary>
    public interface IProvisionFaultPoints
    {
        void Reach(string pointName);
    }
}
