namespace Workshop.ComServices
{
    /// <summary>The company of the current session.</summary>
    public sealed class ActiveCompany
    {
        /// <summary>Creates the description of an open company.</summary>
        public ActiveCompany(string code, string displayName)
        {
            Code = code;
            DisplayName = displayName;
        }

        /// <summary>Company code.</summary>
        public string Code { get; }

        /// <summary>Company name shown to the user.</summary>
        public string DisplayName { get; }
    }
}
