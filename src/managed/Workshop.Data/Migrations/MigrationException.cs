using System;

namespace Workshop.Data.Migrations
{
    /// <summary>Why a migration run was refused or stopped.</summary>
    public enum MigrationFailure
    {
        /// <summary>The database records a version the set does not hold.</summary>
        UnknownVersion,

        /// <summary>A recorded checksum differs from the shipped script.</summary>
        ChecksumMismatch,

        /// <summary>A version is missing from the set or from the history.</summary>
        MissingVersion,

        /// <summary>The database holds objects but no migration history.</summary>
        NotEmpty,

        /// <summary>A script failed; its step was rolled back.</summary>
        StepFailed
    }

    /// <summary>A refused or failed migration run.</summary>
    public sealed class MigrationException : Exception
    {
        internal MigrationException(MigrationFailure failure, int? version, string message, Exception inner = null)
            : base(message, inner)
        {
            Failure = failure;
            Version = version;
        }

        /// <summary>The kind of failure.</summary>
        public MigrationFailure Failure { get; }

        /// <summary>The version concerned; null for <see cref="MigrationFailure.NotEmpty"/>.</summary>
        public int? Version { get; }
    }
}
