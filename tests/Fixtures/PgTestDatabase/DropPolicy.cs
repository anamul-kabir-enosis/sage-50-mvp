using System;
using Workshop.Data.Connections;

namespace Workshop.Data.Tests.Fixtures
{
    /// <summary>Decides which databases a fixture may drop. tests/native/TestDb.h gives the same answers.</summary>
    public static class DropPolicy
    {
        public const string TestPrefix = "wsa_test_";
        public const string CompanyPrefix = "wsa_c_";

        public static bool IsDroppable(string name)
        {
            DatabaseName parsed;
            string error;
            if (!DatabaseName.TryCreate(name, out parsed, out error))
            {
                return false;
            }

            if (string.Equals(name, Environment.GetEnvironmentVariable("WSA_CATALOG_DB"), StringComparison.Ordinal))
            {
                return false;
            }

            return name.StartsWith(TestPrefix, StringComparison.Ordinal) || name.StartsWith(CompanyPrefix, StringComparison.Ordinal);
        }

        public static string RefusalMessage(string name)
        {
            return "Refusing to drop database \"" + name + "\": only throw-away databases whose names start with "
                + TestPrefix + " or " + CompanyPrefix + " may be dropped, never the configured catalog.";
        }
    }
}
