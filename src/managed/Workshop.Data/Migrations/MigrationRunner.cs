namespace Workshop.Data.Migrations
{
    /// <summary>Applies a migration set to one database.</summary>
    public sealed class MigrationRunner
    {
        /// <summary>The company schema version this build works with. Mirrored in SchemaVersion.h.</summary>
        public const int SupportedSchemaVersion = 2;
    }
}
