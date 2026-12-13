using System.Collections.Generic;

namespace Workshop.ComServices
{
    /// <summary>Shipped session source: no company is open.</summary>
    public sealed class SessionStatusProvider : ISessionStatusProvider
    {
        /// <summary>Always <see cref="SessionState.NoCompany"/>.</summary>
        public SessionState State => SessionState.NoCompany;

        /// <summary>Always null.</summary>
        public ActiveCompany ActiveCompany => null;

        /// <summary>Always null.</summary>
        public string SessionId => null;

        /// <summary>Always null: there is no company list.</summary>
        public IReadOnlyList<string> Companies => null;
    }
}
