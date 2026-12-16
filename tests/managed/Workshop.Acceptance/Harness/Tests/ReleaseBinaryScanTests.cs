#if !WSA_TEST_HOOKS
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml.Linq;
using NUnit.Framework;

namespace Workshop.Acceptance.Harness.Tests
{
    /// <summary>Scans the product binaries of a build without fault hooks; run with -Configuration Release.</summary>
    [TestFixture]
    [Category("Unit")]
    public class ReleaseBinaryScanTests
    {
        // Names that exist only in the hook code; the WSA-08 provisioning seam types that ship in Release are not listed.
        private static readonly string[] HookOnlyMarkers =
        {
            "Workshop.Contracts.Testing", "IFaultEffects", "FaultContext", "FaultTimeoutException", "CatalogRefusal",
        };

        // Contract-change #56 terms of the Terms list that the Debug Workshop.Contracts must hold, so a mistyped term cannot pass the scan vacuously.
        private static readonly string[] ContractChange56Terms =
        {
            "provision.migrate", "provision.validate", "provision.reserve_barrier", "provision.catalog_refusal",
            "wsa_test_catalog_refusal", "tr_company_wsa_test_refusal", "FaultRepeat",
        };

        private static readonly string[] Terms = new[]
        {
            "WSA_FAULTS", "Faults",
            "provision.after_create_db", "provision.before_ready", "posting.after_stock_write", "posting.before_commit",
            "item.before_commit", "open.after_native_connect", "open.after_managed_connect", "close.during_critical_write",
            "diag.selftest", "launcher.unhandled_error", "launcher.log_folder_unavailable", "shell.start_failure",
            "view.hello_open_failure",
            "provision.migrate", "provision.validate", "provision.reserve_barrier", "provision.catalog_refusal",
            "wsa_test_catalog_refusal", "tr_company_wsa_test_refusal", "FaultRepeat",
        }.Concat(HookOnlyMarkers).ToArray();

        private static string RepositoryRoot()
        {
            DirectoryInfo directory = new DirectoryInfo(AppSession.OutputFolder);
            while (directory != null && !File.Exists(Path.Combine(directory.FullName, "Workshop.sln")))
            {
                directory = directory.Parent;
            }

            Assert.That(directory, Is.Not.Null, "Workshop.sln was not found above " + AppSession.OutputFolder);
            return directory.FullName;
        }

        // Every project under src/ that builds an EXE or a DLL, as the file name in the output folder.
        private static List<string> ProductBinaries(string root)
        {
            var names = new List<string>();
            foreach (string project in Directory.GetFiles(Path.Combine(root, "src"), "*.*proj", SearchOption.AllDirectories))
            {
                XDocument document = XDocument.Load(project);
                Func<string, string> value = name =>
                    document.Descendants().Where(e => e.Name.LocalName == name).Select(e => e.Value.Trim()).FirstOrDefault();
                string baseName = Path.GetFileNameWithoutExtension(project);
                if (project.EndsWith(".csproj", StringComparison.Ordinal))
                {
                    string type = value("OutputType");
                    names.Add((value("AssemblyName") ?? baseName) + (type == "Exe" || type == "WinExe" ? ".exe" : ".dll"));
                }
                else if (project.EndsWith(".vcxproj", StringComparison.Ordinal))
                {
                    string type = value("ConfigurationType");
                    if (type == "DynamicLibrary")
                    {
                        names.Add((value("TargetName") ?? baseName) + ".dll");
                    }
                    else if (type == "Application")
                    {
                        names.Add((value("TargetName") ?? baseName) + ".exe");
                    }
                }
            }

            return names.Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(n => n, StringComparer.OrdinalIgnoreCase).ToList();
        }

        private static bool Contains(byte[] data, byte[] pattern)
        {
            int last = data.Length - pattern.Length;
            for (int i = 0; i <= last; i++)
            {
                if (data[i] != pattern[0])
                {
                    continue;
                }

                int j = 1;
                while (j < pattern.Length && data[i + j] == pattern[j])
                {
                    j++;
                }

                if (j == pattern.Length)
                {
                    return true;
                }
            }

            return false;
        }

        // Case-sensitive, as single-byte and as UTF-16LE text.
        private static bool ContainsText(byte[] data, string text)
        {
            return Contains(data, Encoding.ASCII.GetBytes(text)) || Contains(data, Encoding.Unicode.GetBytes(text));
        }

        /// <summary>No product binary holds a fault-hook name; the scan itself is proved by a known string and a known export.</summary>
        [Test]
        [Description("US2-AC7")]
        public void Scan_ReleaseProductBinaries_FindsNoFaultHookText()
        {
            List<string> products = ProductBinaries(RepositoryRoot());
            Assert.That(products, Is.Not.Empty, "the project files list no product binary");

            var binaries = new Dictionary<string, byte[]>();
            foreach (string name in products)
            {
                string path = Path.Combine(AppSession.OutputFolder, name);
                Assert.That(File.Exists(path), Is.True, "the product binary is missing from the output folder: " + name);
                binaries[name] = File.ReadAllBytes(path);
            }

            Assert.That(
                binaries.Values.Any(data => ContainsText(data, "Workshop Accounting")), Is.True,
                "control: no product binary holds 'Workshop Accounting'");
            Assert.That(
                binaries.Values.Any(data => ContainsText(data, "WsBridge_Log")), Is.True,
                "control: no product binary holds the export WsBridge_Log");

            var found = new List<string>();
            foreach (var binary in binaries)
            {
                found.AddRange(Terms.Where(term => ContainsText(binary.Value, term)).Select(term => binary.Key + ": " + term));
            }

            Assert.That(found, Is.Empty, "RED: fault-hook text in the product binaries");
        }

        /// <summary>Positive control: the hook-only markers are found in the Debug build of Workshop.Contracts, which holds the hook code.</summary>
        [Test]
        [Description("US2-AC7")]
        public void Scan_DebugContractsBinary_FindsEveryHookOnlyMarker()
        {
            string debugContracts = Path.Combine(RepositoryRoot(), "out", "Debug", "Workshop.Contracts.dll");
            if (!File.Exists(debugContracts))
            {
                Assert.Ignore("no Debug build of Workshop.Contracts at " + debugContracts);
            }

            byte[] data = File.ReadAllBytes(debugContracts);
            string[] missing = HookOnlyMarkers.Where(marker => !ContainsText(data, marker)).ToArray();
            Assert.That(missing, Is.Empty, "the scan terms miss the hook code of the Debug build: " + string.Join(", ", missing));
        }

        /// <summary>Positive control: every contract-change #56 scan term is found in the Debug build of Workshop.Contracts.</summary>
        [Test]
        [Description("CC56-AC15")]
        public void Scan_DebugContractsBinary_FindsEveryContractChange56Term()
        {
            string debugContracts = Path.Combine(RepositoryRoot(), "out", "Debug", "Workshop.Contracts.dll");
            if (!File.Exists(debugContracts))
            {
                Assert.Ignore("no Debug build of Workshop.Contracts at " + debugContracts);
            }

            byte[] data = File.ReadAllBytes(debugContracts);
            string[] notInTerms = ContractChange56Terms.Where(term => !Terms.Contains(term)).ToArray();
            Assert.That(notInTerms, Is.Empty, "the control lists terms that the scan does not search for: " + string.Join(", ", notInTerms));

            string[] missing = ContractChange56Terms.Where(term => !ContainsText(data, term)).ToArray();
            Assert.That(missing, Is.Empty, "the Debug build lacks scan terms (mistyped or stale): " + string.Join(", ", missing));
        }
    }
}
#endif
