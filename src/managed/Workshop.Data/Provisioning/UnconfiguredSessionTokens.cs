using Workshop.Core.Company;

namespace Workshop.Data.Provisioning
{
    /// <summary>
    /// Stands in for the production session-token validator (WSA-09, issue 57) until it is supplied.
    /// It refuses every token, so no company write runs through the bridge before that seam is filled.
    /// </summary>
    public sealed class UnconfiguredSessionTokens : ISessionTokenValidator
    {
        public bool IsValid(string sessionToken)
        {
            return false;
        }
    }
}
