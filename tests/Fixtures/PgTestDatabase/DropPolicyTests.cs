using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;

namespace Workshop.Data.Tests.Fixtures
{
    [TestFixture]
    [Category("Unit")]
    public class DropPolicyTests
    {
        [Test]
        [Description("US5-AC2")]
        public void IsDroppable_PostgresAndCatalogNames_IsFalseNamingAllowedPrefixes()
        {
            foreach (var name in new[] { "postgres", "wsa_catalog_wsa05" })
            {
                Assert.That(DropPolicy.IsDroppable(name), Is.False, "RED: " + name + " must be refused");
                var text = DropPolicy.RefusalMessage(name);
                Assert.That(text, Does.Contain("wsa_test_").And.Contain("wsa_c_"), "RED: refusal must name the allowed prefixes");
            }
        }

        [Test]
        [Description("US5-AC4")]
        public void IsDroppable_EachNameInSharedCasesFile_MatchesExpectedAnswer()
        {
            var cases = LoadCases();
            Assert.That(cases, Is.Not.Empty, "DropPolicyCases.txt has no cases");

            var wrong = new List<string>();
            foreach (var entry in cases)
            {
                if (DropPolicy.IsDroppable(entry.Key) != entry.Value)
                {
                    wrong.Add("'" + entry.Key + "' expected " + entry.Value);
                }
            }

            Assert.That(wrong, Is.Empty, "RED: the policy answer differs from the shared list");
        }

        [Test]
        [NonParallelizable]
        [Description("US5-AC2")]
        public void IsDroppable_ConfiguredCatalogWithAllowedPrefix_IsFalse()
        {
            const string catalog = "wsa_test_configured_catalog";
            var previous = Environment.GetEnvironmentVariable("WSA_CATALOG_DB");
            try
            {
                Environment.SetEnvironmentVariable("WSA_CATALOG_DB", catalog);
                Assert.That(DropPolicy.IsDroppable(catalog), Is.False, "RED: the configured catalog must be refused");
            }
            finally
            {
                Environment.SetEnvironmentVariable("WSA_CATALOG_DB", previous);
            }
        }

        private static List<KeyValuePair<string, bool>> LoadCases()
        {
            var directory = new DirectoryInfo(Path.GetDirectoryName(typeof(DropPolicyTests).Assembly.Location));
            while (directory != null && !File.Exists(Path.Combine(directory.FullName, "Workshop.sln")))
            {
                directory = directory.Parent;
            }

            Assert.That(directory, Is.Not.Null, "Workshop.sln was not found above the test assembly");
            var cases = new List<KeyValuePair<string, bool>>();
            foreach (var line in File.ReadAllLines(Path.Combine(directory.FullName, "tests", "Fixtures", "DropPolicyCases.txt")))
            {
                var tab = line.IndexOf('\t');
                if (tab < 0 || line.StartsWith("#", StringComparison.Ordinal))
                {
                    continue;
                }

                cases.Add(new KeyValuePair<string, bool>(line.Substring(0, tab), line.Substring(tab + 1) == "true"));
            }

            return cases;
        }
    }
}
