using System.Collections.Generic;

namespace Workshop.Acceptance.Harness
{
    /// <summary>Owns the application instances of one check and ends them with the check.</summary>
    public sealed class CheckScope
    {
        /// <summary>Creates the scope of the named check.</summary>
        public CheckScope(string checkName)
        {
        }

        /// <summary>Starts an instance of the application that belongs to this check.</summary>
        public AppSession Launch(IEnumerable<string> args = null, IDictionary<string, string> environment = null)
        {
            return new AppSession();
        }

        /// <summary>Ends the instances of this check and keeps evidence when it failed.</summary>
        public CheckReport End(bool checkFailed)
        {
            return new CheckReport();
        }
    }

    /// <summary>The outcome of ending a check.</summary>
    public sealed class CheckReport
    {
        /// <summary>Whether the check failed.</summary>
        public bool Failed => false;

        /// <summary>Why the check failed.</summary>
        public IReadOnlyList<string> Reasons => new string[0];

        /// <summary>The folder under TestResults that holds the evidence, or null when nothing was saved.</summary>
        public string EvidenceFolder => null;
    }
}
