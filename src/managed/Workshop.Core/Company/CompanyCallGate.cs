using System;

namespace Workshop.Core.Company
{
    /// <summary>Raised when a call carries no valid session token. The operation is not invoked.</summary>
    public sealed class SessionTokenRefusedException : Exception
    {
        public SessionTokenRefusedException()
            : base("Missing or invalid session token")
        {
        }
    }

    /// <summary>Runs a catalog operation only after the session token is valid.</summary>
    public sealed class CompanyCallGate
    {
        private readonly ISessionTokenValidator _validator;

        public CompanyCallGate(ISessionTokenValidator validator)
        {
            _validator = validator ?? throw new ArgumentNullException(nameof(validator));
        }

        public T Run<T>(string sessionToken, Func<T> operation)
        {
            if (operation == null)
            {
                throw new ArgumentNullException(nameof(operation));
            }

            if (string.IsNullOrWhiteSpace(sessionToken) || !_validator.IsValid(sessionToken))
            {
                throw new SessionTokenRefusedException();
            }

            return operation();
        }
    }
}
