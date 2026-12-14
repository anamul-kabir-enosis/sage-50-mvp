using System;
using System.Globalization;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace Workshop.Data.Tests.Migrations.Support
{
    /// <summary>The supported schema version that native code compiles in.</summary>
    internal static class SchemaVersionHeader
    {
        private const string HeaderPath = "src/native/Workshop.Common/SchemaVersion.h";

        public static int ReadNativeVersion()
        {
            var match = Regex.Match(RepositoryFiles.ReadText(HeaderPath), @"constexpr\s+int\s+kSupportedSchemaVersion\s*=\s*(\d+)\s*;");
            Assert.That(match.Success, Is.True, HeaderPath + " does not define kSupportedSchemaVersion");
            return int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);
        }

        public static void AssertVersionsAgree(int managed, int native)
        {
            if (managed != native)
            {
                throw new InvalidOperationException("Schema versions differ: managed " + managed + ", native " + native + ".");
            }
        }
    }
}
