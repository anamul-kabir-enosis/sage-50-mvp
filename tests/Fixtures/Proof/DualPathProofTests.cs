using System;
using System.Diagnostics;
using System.IO;
using Npgsql;
using NUnit.Framework;
using Workshop.Data.Connections;

namespace Workshop.Data.Tests.Proof
{
    /// <summary>Settings and script access for the tests that use the shared wsa_proof database.</summary>
    internal static class ProofEnvironment
    {
        public const string ExpectedLine = "WSA-PROOF|1|ALDER|12.50|2026-01-01";

        public static ConnectionSettings App()
        {
            return Settings("workshop_app", "WSA_APP_PASSWORD");
        }

        public static ConnectionSettings Provisioner()
        {
            return Settings("workshop_provisioner", "WSA_PROVISIONER_PASSWORD");
        }

        public static string ScriptPath(string name)
        {
            var directory = new DirectoryInfo(Path.GetDirectoryName(typeof(ProofEnvironment).Assembly.Location));
            while (directory != null && !File.Exists(Path.Combine(directory.FullName, "Workshop.sln")))
            {
                directory = directory.Parent;
            }

            Assert.That(directory, Is.Not.Null, "Workshop.sln was not found above the test assembly");
            var path = Path.Combine(directory.FullName, "db", "proof", name);
            Assert.That(File.Exists(path), Is.True, "RED: db/proof/" + name + " is missing");
            return path;
        }

        public static void Execute(string sql, params NpgsqlParameter[] parameters)
        {
            using (var connection = NpgsqlConnectionFactory.Open(Provisioner(), DatabaseName.Create("wsa_proof")))
            using (var command = new NpgsqlCommand(sql, connection))
            {
                command.Parameters.AddRange(parameters);
                command.ExecuteNonQuery();
            }
        }

        /// <summary>Puts the original single row back by running proof.sql.</summary>
        public static void RestoreProofRow()
        {
            Execute(File.ReadAllText(ScriptPath("proof.sql")));
        }

        private static ConnectionSettings Settings(string role, string passwordVariable)
        {
            var password = Environment.GetEnvironmentVariable(passwordVariable);
            Assert.That(password, Is.Not.Null.And.Not.Empty, passwordVariable + " must be set for the proof tests");
            var settings = new ConnectionSettings { Role = role, Password = password };
            var host = Environment.GetEnvironmentVariable("WSA_PG_HOST");
            if (!string.IsNullOrEmpty(host))
            {
                settings.Host = host;
            }

            var port = Environment.GetEnvironmentVariable("WSA_PG_PORT");
            if (!string.IsNullOrEmpty(port))
            {
                settings.Port = int.Parse(port, System.Globalization.CultureInfo.InvariantCulture);
            }

            return settings;
        }
    }

    [TestFixture]
    [Category("Integration")]
    [NonParallelizable]
    public class DualPathProofTests
    {
        [Test]
        [Description("US2-AC1")]
        public void Proof_BothPathsReadSameRow_PrintsMatch()
        {
            var result = DiagnosticsSelfTest.Run(ProofEnvironment.App(), new NativeProofRowProcessReader().ReadLine);

            var report = DiagnosticsSelfTest.Render(result);
            TestContext.Progress.WriteLine(report);
            Assert.That(report, Is.EqualTo("MATCH"));
            Assert.That(result.IsMatch, Is.True);
            Assert.That(result.NpgsqlRow.ToCanonical(), Is.EqualTo(ProofEnvironment.ExpectedLine));
            Assert.That(result.AdoRow.ToCanonical(), Is.EqualTo(ProofEnvironment.ExpectedLine));
        }

        [Test]
        [Description("US2-AC2")]
        public void Proof_AmountChangedTo1251_NamesFieldAndBothValuesAndRestoresRow()
        {
            ProofEnvironment.ScriptPath("proof.sql");
            SelfTestResult result;
            try
            {
                ProofEnvironment.Execute(
                    "update public.proof_row set amount = @amount where id = @id",
                    new NpgsqlParameter("amount", 12.51m),
                    new NpgsqlParameter("id", 1));

                result = DiagnosticsSelfTest.Run(ProofEnvironment.App(), new NativeProofRowProcessReader().ReadLine);
            }
            finally
            {
                ProofEnvironment.RestoreProofRow();
            }

            TestContext.Progress.WriteLine(result.Report);
            Assert.That(result.IsMatch, Is.False);
            Assert.That(result.Report, Is.EqualTo("MISMATCH field=amount expected=12.50 npgsql=12.51 ado=12.51"));
            var restored = DiagnosticsSelfTest.Run(ProofEnvironment.App(), () => ProofEnvironment.ExpectedLine);
            Assert.That(restored.NpgsqlRow.ToCanonical(), Is.EqualTo(ProofEnvironment.ExpectedLine), "the amount must be restored to 12.50");
        }

        [Test]
        [Description("US2-AC3")]
        public void Proof_Amount1250_IsExactlyTwoDecimalsOnNpgsqlPath()
        {
            var result = DiagnosticsSelfTest.Run(ProofEnvironment.App(), () => ProofEnvironment.ExpectedLine);

            Assert.That(result.NpgsqlRow.Amount, Is.EqualTo(12.50m));
            Assert.That((decimal.GetBits(result.NpgsqlRow.Amount)[3] >> 16) & 0xFF, Is.EqualTo(2), "amount scale");
            Assert.That(result.NpgsqlRow.ToCanonical(), Does.Contain("|12.50|"));
        }

        [Test]
        [Description("US2-AC4")]
        public void ProofScript_RunTwice_LeavesOneOriginalRow()
        {
            var script = ProofEnvironment.ScriptPath("Initialize-ProofDb.ps1");
            RunScript(script);
            try
            {
                ProofEnvironment.Execute(
                    "update public.proof_row set label = @label, amount = @amount where id = @id",
                    new NpgsqlParameter("label", "BIRCH"),
                    new NpgsqlParameter("amount", 99.99m),
                    new NpgsqlParameter("id", 1));
                ProofEnvironment.Execute(
                    "insert into public.proof_row (id, label, amount, created) values (@id, @label, @amount, @created)",
                    new NpgsqlParameter("id", 2),
                    new NpgsqlParameter("label", "BIRCH"),
                    new NpgsqlParameter("amount", 1.00m),
                    new NpgsqlParameter("created", NpgsqlTypes.NpgsqlDbType.Date) { Value = new DateTime(2026, 1, 2) });

                RunScript(script);

                using (var connection = NpgsqlConnectionFactory.Open(ProofEnvironment.App(), DatabaseName.Create("wsa_proof")))
                using (var command = new NpgsqlCommand("select id, label, amount, created from public.proof_row order by id", connection))
                using (var reader = command.ExecuteReader())
                {
                    Assert.That(reader.Read(), Is.True);
                    Assert.That(reader.GetInt32(0), Is.EqualTo(1));
                    Assert.That(reader.GetString(1), Is.EqualTo("ALDER"));
                    Assert.That(reader.GetDecimal(2), Is.EqualTo(12.50m));
                    Assert.That(reader.GetDateTime(3), Is.EqualTo(new DateTime(2026, 1, 1)));
                    Assert.That(reader.Read(), Is.False, "exactly one proof row");
                }
            }
            finally
            {
                ProofEnvironment.RestoreProofRow();
            }
        }

        [TestCase("wsa_catalog_wsa05", false)]
        [TestCase("wsa_catalog", false)]
        [TestCase("postgres", false)]
        [TestCase("wsa_proofx", false)]
        [TestCase("wsa_proof_", false)]
        [TestCase("wsa_proof", true)]
        [TestCase("wsa_proof_alder", true)]
        [Description("US2-AC4")]
        public void ProofScript_DatabaseName_OnlyProofNamesPassTheCheck(string database, bool allowed)
        {
            var script = ProofEnvironment.ScriptPath("Initialize-ProofDb.ps1");

            // Port 1 is not served, so no case can reach a database: proof.sql never runs here.
            var run = StartScript(script, " -DatabaseName " + database, "1");

            Assert.That(run.ExitCode, Is.EqualTo(1), run.Output);
            Assert.That(
                run.Output,
                Does.Contain(allowed ? "Database probe failed" : "database name '" + database + "' is not allowed"),
                "RED: only wsa_proof names may get as far as a connection");
        }

        private static void RunScript(string script)
        {
            var run = StartScript(script, string.Empty, null);
            Assert.That(run.ExitCode, Is.EqualTo(0), run.Output);
        }

        // The script reads the passwords from the inherited environment; none is passed as an argument.
        private static (int ExitCode, string Output) StartScript(string script, string arguments, string port)
        {
            var start = new ProcessStartInfo("pwsh", "-NoProfile -NonInteractive -File \"" + script + "\"" + arguments)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            if (port != null)
            {
                start.EnvironmentVariables["WSA_PG_PORT"] = port;
            }

            using (var process = Process.Start(start))
            {
                var error = process.StandardError.ReadToEndAsync();
                var output = process.StandardOutput.ReadToEnd();
                Assert.That(process.WaitForExit(120000), Is.True, "Initialize-ProofDb.ps1 did not finish");
                return (process.ExitCode, output + error.Result);
            }
        }
    }
}
