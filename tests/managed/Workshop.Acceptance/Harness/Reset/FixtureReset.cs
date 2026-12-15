using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;

namespace Workshop.Acceptance.Harness
{
    /// <summary>Previews or runs tools/reset-fixtures.ps1 against one catalog database.</summary>
    public sealed class FixtureReset
    {
        private const int TimeoutMilliseconds = 300000;

        private readonly string _catalogDatabase;
        private readonly Dictionary<string, string> _environment;

        /// <summary>Binds the reset to a catalog; the environment entries are added for the script.</summary>
        public FixtureReset(string catalogDatabase, IDictionary<string, string> environment = null)
        {
            // Without a catalog the script would fall back to the developer's own.
            if (string.IsNullOrEmpty(catalogDatabase))
            {
                throw new ArgumentException("A catalog database is required.", nameof(catalogDatabase));
            }
            _catalogDatabase = catalogDatabase;
            _environment = new Dictionary<string, string>(environment ?? new Dictionary<string, string>());
        }

        /// <summary>Reports what a reset would do, without a change.</summary>
        public ResetResult Preview(string database = null)
        {
            return Run(true, database);
        }

        /// <summary>Drops the listed fixture databases and their entries.</summary>
        public ResetResult Reset(string database = null)
        {
            return Run(false, database);
        }

        private ResetResult Run(bool preview, string database)
        {
            var arguments = new List<string>
            {
                "-NoProfile", "-NonInteractive", "-File",
                Path.Combine(PsqlClient.FindRepositoryRoot(), "tools", "reset-fixtures.ps1"),
            };
            if (preview)
            {
                arguments.Add("-WhatIf");
            }
            if (database != null)
            {
                arguments.Add("-Database");
                arguments.Add(database);
            }

            var start = new ProcessStartInfo("pwsh", string.Join(" ", arguments.Select(PsqlClient.Quote)))
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8,
            };
            foreach (var entry in _environment)
            {
                start.EnvironmentVariables[entry.Key] = entry.Value;
            }
            start.EnvironmentVariables["WSA_CATALOG_DB"] = _catalogDatabase;

            using (var process = Process.Start(start))
            {
                var output = process.StandardOutput.ReadToEndAsync();
                var error = process.StandardError.ReadToEndAsync();
                if (!process.WaitForExit(TimeoutMilliseconds))
                {
                    process.Kill();
                    throw new HarnessException("The fixture reset did not end within 5 minutes.");
                }
                return new ResetResult(process.ExitCode, output.Result + error.Result);
            }
        }
    }

    /// <summary>What one run of the reset reported.</summary>
    public sealed class ResetResult
    {
        private readonly List<string[]> _lines;

        internal ResetResult(int exitCode, string output)
        {
            ExitCode = exitCode;
            Output = output;
            _lines = output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(line => line.Split('\t'))
                .Where(fields => fields.Length > 2 && fields[0] == "WSA-RESET")
                .ToList();
        }

        /// <summary>The exit code of the script.</summary>
        public int ExitCode { get; }

        /// <summary>The catalog the run worked on.</summary>
        public string Catalog => Tagged("CATALOG").Select(fields => fields[2]).FirstOrDefault() ?? string.Empty;

        /// <summary>The databases a preview would remove.</summary>
        public IReadOnlyList<string> WouldRemove => Tagged("WOULD-REMOVE").Select(fields => fields[2]).ToList();

        /// <summary>The databases that were removed.</summary>
        public IReadOnlyList<string> Removed => Tagged("REMOVED").Select(fields => fields[2]).ToList();

        /// <summary>The databases the run refused to touch.</summary>
        public IReadOnlyList<ResetProblem> Refused => Problems("REFUSED");

        /// <summary>The databases that could not be removed.</summary>
        public IReadOnlyList<ResetProblem> Failed => Problems("FAILED");

        /// <summary>The complete output of the script.</summary>
        public string Output { get; }

        private IEnumerable<string[]> Tagged(string tag)
        {
            return _lines.Where(fields => fields[1] == tag);
        }

        private IReadOnlyList<ResetProblem> Problems(string tag)
        {
            return Tagged(tag)
                .Select(fields => new ResetProblem(fields[2], fields.Length > 3 ? fields[3] : string.Empty))
                .ToList();
        }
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
