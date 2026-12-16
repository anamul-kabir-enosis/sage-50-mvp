using System;

namespace Workshop.Core.Company
{
    /// <summary>The server's answer to a database state check after a cleanup attempt (FR-011).</summary>
    public enum DatabaseState
    {
        Exists,
        Absent,
        Unknown,
    }

    /// <summary>What a failed attempt leaves for the creator pointer and the database (FR-019).</summary>
    public enum CleanupOutcome
    {
        Cleared,
        Leftover,
        PossibleLeftover,
    }

    public static class DatabaseStateDecision
    {
        public static CleanupOutcome Decide(DatabaseState state)
        {
            switch (state)
            {
                case DatabaseState.Absent:
                    return CleanupOutcome.Cleared;
                case DatabaseState.Exists:
                    return CleanupOutcome.Leftover;
                case DatabaseState.Unknown:
                    return CleanupOutcome.PossibleLeftover;
                default:
                    throw new ArgumentOutOfRangeException(nameof(state));
            }
        }
    }
}
