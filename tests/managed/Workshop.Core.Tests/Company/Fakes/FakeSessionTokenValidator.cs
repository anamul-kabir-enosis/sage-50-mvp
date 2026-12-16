using System;
using System.Collections.Generic;
using Workshop.Core.Company;

namespace Workshop.Core.Tests.Company.Fakes
{
    public sealed class FakeSessionTokenValidator : ISessionTokenValidator
    {
        private readonly HashSet<string> _valid;

        public FakeSessionTokenValidator(params string[] validTokens)
        {
            _valid = new HashSet<string>(validTokens ?? Array.Empty<string>(), StringComparer.Ordinal);
        }

        public int Calls { get; private set; }

        public bool IsValid(string sessionToken)
        {
            Calls++;
            return sessionToken != null && _valid.Contains(sessionToken);
        }
    }
}
