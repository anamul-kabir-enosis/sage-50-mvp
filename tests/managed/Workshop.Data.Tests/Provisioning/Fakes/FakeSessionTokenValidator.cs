using System;
using System.Collections.Generic;
using Workshop.Core.Company;

namespace Workshop.Data.Tests.Provisioning.Fakes
{
    /// <summary>Test-owned session token stub (G-5): accepts only the tokens it is given.</summary>
    public sealed class FakeSessionTokenValidator : ISessionTokenValidator
    {
        private readonly HashSet<string> _valid;

        public FakeSessionTokenValidator(params string[] validTokens)
        {
            _valid = new HashSet<string>(validTokens ?? new string[0], StringComparer.Ordinal);
        }

        public bool IsValid(string sessionToken)
        {
            return sessionToken != null && _valid.Contains(sessionToken);
        }
    }
}
