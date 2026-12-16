namespace Workshop.Core.Company
{
    /// <summary>Checks a session token before any catalog read or write (FR-015, FR-016; G-5 seam).</summary>
    public interface ISessionTokenValidator
    {
        bool IsValid(string sessionToken);
    }
}
