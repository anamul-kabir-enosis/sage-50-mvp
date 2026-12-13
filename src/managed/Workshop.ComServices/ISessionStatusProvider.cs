using System.Collections.Generic;

namespace Workshop.ComServices
{
    /// <summary>Source of the answers of the session-status service. It is read only.</summary>
    public interface ISessionStatusProvider
    {
        /// <summary>Current session state.</summary>
        SessionState State { get; }

        /// <summary>Company of the session, or null when there is none.</summary>
        ActiveCompany ActiveCompany { get; }

        /// <summary>Session token, null or empty when there is none.</summary>
        string SessionId { get; }

        /// <summary>Company codes. Null means that there is no list; an empty list means no companies.</summary>
        IReadOnlyList<string> Companies { get; }
    }
}
