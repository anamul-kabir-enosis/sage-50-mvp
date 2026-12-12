using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Xml.Linq;
using Npgsql;
using NUnit.Framework;
using Workshop.Data.Connections;
using Workshop.Data.Tests.Proof;

namespace Workshop.Data.Tests.Connections
{
    /// <summary>Test-side start of the managed path: the pin check runs first, and only then a connection opens.</summary>
    internal static class ManagedPathStart
    {
        public static Version LoadedVersion(string package)
        {
            return Assembly.Load(package).GetName().Version;
        }

        public static Func<string, Version> WithFault(string package, Version version)
        {
            return name => name == package ? version : LoadedVersion(name);
        }

        public static NpgsqlConnection Open(ConnectionSettings settings, Func<string, Version> loaded)
        {
            PackagePins.Verify(loaded);
            return NpgsqlConnectionFactory.Open(settings, DatabaseName.Create("wsa_proof"));
        }
    }

    [TestFixture]
    public class PackagePinsTests
    {
        [Test]
        [Category("Unit")]
        [Description("US7-AC2")]
        public void Verify_LoadedVersionDiffersFromPin_ThrowsNamingPackage()
        {
            var fault = new Version(0, 0, 0, 1);
            foreach (var package in new[] { "Npgsql", "System.Text.Json" })
            {
                var failure = Assert.Throws<PackagePinException>(
                    () => PackagePins.Verify(ManagedPathStart.WithFault(package, fault)));

                Assert.That(failure.Message, Does.Contain("\"" + package + "\""));
                Assert.That(failure.Message, Does.Contain(PackagePins.Expected[package]));
                Assert.That(failure.Message, Does.Contain(fault.ToString()));
            }

            var missing = Assert.Throws<PackagePinException>(
                () => PackagePins.Verify(ManagedPathStart.WithFault("System.Memory", null)));
            Assert.That(missing.Message, Does.Contain("\"System.Memory\""));
        }

        [Test]
        [Category("Unit")]
        [Description("US7-AC2")]
        public void Run_FaultedPackageVersion_StopsBeforeAnyConnection()
        {
            // Port 1 is not served: a connection attempt would fail with a connection error, not with the pin error.
            var settings = new ConnectionSettings { Host = "localhost", Port = 1, Role = "workshop_app", Password = "unused" };
            var nativeReads = 0;

            var failure = Assert.Throws<PackagePinException>(
                () => DiagnosticsSelfTest.Run(
                    settings,
                    () =>
                    {
                        nativeReads++;
                        return ProofEnvironment.ExpectedLine;
                    },
                    ManagedPathStart.WithFault("Npgsql", new Version(0, 0, 0, 1))),
                "RED: the pin check must stop the run before the connection");

            Assert.That(failure.Message, Does.Contain("\"Npgsql\""));
            Assert.That(nativeReads, Is.EqualTo(0));
        }

        [Test]
        [Category("Unit")]
        [Description("US7-AC2")]
        public void LoadedVersion_PackageOrUnknownName_ReturnsAssemblyVersionOrNull()
        {
            Assert.That(PackagePins.LoadedVersion("Npgsql"), Is.EqualTo(ManagedPathStart.LoadedVersion("Npgsql")), "RED: loaded version");
            Assert.That(PackagePins.LoadedVersion("Wsa.No.Such.Package"), Is.Null);
        }

        [Test]
        [Category("Unit")]
        [Description("US7-AC2")]
        public void Expected_PinItems_MatchLockFileResolvedVersions()
        {
            var path = Path.Combine(RepositoryRoot(), "src", "managed", "Workshop.Data", "packages.lock.json");
            var locked = new Dictionary<string, string>();
            using (var document = JsonDocument.Parse(File.ReadAllText(path)))
            {
                foreach (var framework in document.RootElement.GetProperty("dependencies").EnumerateObject())
                {
                    foreach (var package in framework.Value.EnumerateObject())
                    {
                        if (package.Value.GetProperty("type").GetString() != "Project")
                        {
                            locked[package.Name] = package.Value.GetProperty("resolved").GetString();
                        }
                    }
                }
            }

            Assert.That(PackagePins.Expected, Is.EquivalentTo(locked));
        }

        [Test]
        [Category("Integration")]
        [Description("US7-AC2")]
        public void Start_PinnedPackages_LoadAtPinnedVersionsAndRedirectsMatch()
        {
            var settings = ProofEnvironment.App();
            using (var connection = ManagedPathStart.Open(settings, ManagedPathStart.LoadedVersion))
            {
                Assert.That(connection.State, Is.EqualTo(System.Data.ConnectionState.Open));
            }

            var informational = typeof(NpgsqlConnection).Assembly
                .GetCustomAttribute<AssemblyInformationalVersionAttribute>().InformationalVersion;
            Assert.That(informational.Split('+')[0], Is.EqualTo(PackagePins.Expected["Npgsql"]));

            var testAssembly = new Uri(typeof(PackagePinsTests).Assembly.CodeBase).LocalPath;
            var launcher = Path.Combine(Path.GetDirectoryName(testAssembly), "Workshop.Launcher.exe");
            foreach (var config in new[] { testAssembly + ".config", launcher + ".config" })
            {
                var redirects = PinnedRedirects(config);
                Assert.That(redirects, Is.Not.Empty, "no binding redirect for a pinned package in " + config);
                foreach (var redirect in redirects)
                {
                    Assert.That(
                        redirect.Value,
                        Is.EqualTo(ManagedPathStart.LoadedVersion(redirect.Key).ToString()),
                        redirect.Key + " in " + config);
                }
            }

            var failure = Assert.Throws<PackagePinException>(
                () => ManagedPathStart.Open(settings, ManagedPathStart.WithFault("Npgsql", new Version(0, 0, 0, 1))));
            Assert.That(failure.Message, Does.Contain("\"Npgsql\""));
        }

        private static List<KeyValuePair<string, string>> PinnedRedirects(string configPath)
        {
            XNamespace ns = "urn:schemas-microsoft-com:asm.v1";
            return XDocument.Load(configPath)
                .Descendants(ns + "dependentAssembly")
                .Where(e => e.Element(ns + "bindingRedirect") != null)
                .Select(e => new KeyValuePair<string, string>(
                    (string)e.Element(ns + "assemblyIdentity").Attribute("name"),
                    (string)e.Element(ns + "bindingRedirect").Attribute("newVersion")))
                .Where(r => PackagePins.Expected.ContainsKey(r.Key))
                .ToList();
        }

        private static string RepositoryRoot()
        {
            var directory = new DirectoryInfo(Path.GetDirectoryName(typeof(PackagePinsTests).Assembly.Location));
            while (directory != null && !File.Exists(Path.Combine(directory.FullName, "Workshop.sln")))
            {
                directory = directory.Parent;
            }

            Assert.That(directory, Is.Not.Null, "Workshop.sln was not found above the test assembly");
            return directory.FullName;
        }
    }
}
