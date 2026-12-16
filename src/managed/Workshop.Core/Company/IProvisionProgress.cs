namespace Workshop.Core.Company
{
    /// <summary>Receives a notification at each provisioning step boundary (FR-015).</summary>
    public interface IProvisionProgress
    {
        void Report(string step);
    }
}
