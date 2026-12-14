using System.Collections.Generic;

namespace Workshop.Acceptance.Harness
{
    /// <summary>Previews or runs tools/reset-fixtures.ps1 against one catalog database.</summary>
    public sealed class FixtureReset
    {
        /// <summary>Binds the reset to a catalog; the environment entries are added for the script.</summary>
        public FixtureReset(string catalogDatabase, IDictionary<string, string> environment = null)
        {
        }

        /// <summary>Reports what a reset would do, without a change.</summary>
        public ResetResult Preview(string database = null)
        {
            return new ResetResult();
        }

        /// <summary>Drops the listed fixture databases and their entries.</summary>
        public ResetResult Reset(string database = null)
        {
            return new ResetResult();
        }
    }

    /// <summary>What one run of the reset reported.</summary>
    public sealed class ResetResult
    {
        /// <summary>The exit code of the script.</summary>
        public int ExitCode => -1;

        /// <summary>The catalog the run worked on.</summary>
        public string Catalog => string.Empty;

        /// <summary>The databases a preview would remove.</summary>
        public IReadOnlyList<string> WouldRemove => new string[0];

        /// <summary>The databases that were removed.</summary>
        public IReadOnlyList<string> Removed => new string[0];

        /// <summary>The databases the run refused to touch.</summary>
        public IReadOnlyList<ResetProblem> Refused => new ResetProblem[0];

        /// <summary>The databases that could not be removed.</summary>
        public IReadOnlyList<ResetProblem> Failed => new ResetProblem[0];

        /// <summary>The complete output of the script.</summary>
        public string Output => string.Empty;
    }

    /// <summary>A database the reset did not remove, and why.</summary>
    public sealed class ResetProblem
    {
        internal ResetProblem(string database, string reason)
        {
            Database = database;
            Reason = reason;
        }

        /// <summary>The database name.</summary>
        public string Database { get; }

        /// <summary>Why it was not removed.</summary>
        public string Reason { get; }
    }
}
