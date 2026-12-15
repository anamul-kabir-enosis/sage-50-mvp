using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;

namespace Workshop.Acceptance.Harness
{
    /// <summary>Runs SQL through psql as one role; the password is never an argument and never printed.</summary>
    internal sealed class PsqlClient
    {
        internal const string ProvisionerRole = "workshop_provisioner";
        internal const string ProvisionerPasswordVariable = "WSA_PROVISIONER_PASSWORD";
        internal const string AppRole = "workshop_app";
        internal const string AppPasswordVariable = "WSA_APP_PASSWORD";

        private const int TimeoutMilliseconds = 60000;
        private static readonly Encoding Utf8 = new UTF8Encoding(false);

        private readonly string _role;
        private readonly string _password;

        internal PsqlClient(string role = ProvisionerRole, string passwordVariable = ProvisionerPasswordVariable)
        {
            _role = role;
            _password = ReadPassword(passwordVariable);
        }

        /// <summary>
        /// Runs the script against the database and returns its rows; throws when psql does not exit with 0.
        /// The script names a variable as :'name' (value) or :"name" (identifier).
        /// </summary>
        internal string Run(string database, string sql, IDictionary<string, string> variables = null)
        {
            var start = StartInfo(database, variables);

            using (var process = Process.Start(start))
            {
                var output = process.StandardOutput.ReadToEndAsync();
                var error = process.StandardError.ReadToEndAsync();
                try
                {
                    byte[] script = Utf8.GetBytes(sql + "\n");
                    process.StandardInput.BaseStream.Write(script, 0, script.Length);
                    process.StandardInput.BaseStream.Close();
                }
                catch (IOException)
                {
                    // psql ended before it read the script; its exit code and message say why.
                }
                if (!process.WaitForExit(TimeoutMilliseconds))
                {
                    process.Kill();
                    throw new HarnessException("psql did not end within 60 seconds on " + database + ".");
                }
                if (process.ExitCode != 0)
                {
                    throw new HarnessException("psql as " + _role + " on " + database + " ended with exit code "
                        + process.ExitCode + ": " + error.Result.Trim().Replace(_password, "***"));
                }
                return output.Result.Replace("\r\n", "\n").TrimEnd('\n');
            }
        }

        /// <summary>Keeps one session open on the database until it is disposed.</summary>
        internal IDisposable Hold(string database)
        {
            var process = Process.Start(StartInfo(database, null));
            var session = new HeldSession(process);
            var clock = Stopwatch.StartNew();
            while (Run("postgres", "SELECT count(*) FROM pg_stat_activity WHERE datname = :'name';",
                new Dictionary<string, string> { { "name", database } }) == "0")
            {
                if (process.HasExited || clock.ElapsedMilliseconds > TimeoutMilliseconds)
                {
                    session.Dispose();
                    throw new HarnessException("psql did not open a session on " + database + ".");
                }
                Thread.Sleep(100);
            }
            return session;
        }

        private ProcessStartInfo StartInfo(string database, IDictionary<string, string> variables)
        {
            var arguments = new List<string>
            {
                "-X", "-w", "-q", "-t", "-A", "-v", "ON_ERROR_STOP=1",
                "-h", Setting("WSA_PG_HOST", "localhost"), "-p", Setting("WSA_PG_PORT", "5432"),
                "-U", _role, "-d", database,
            };
            foreach (var variable in variables ?? new Dictionary<string, string>())
            {
                arguments.Add("-v");
                arguments.Add(variable.Key + "=" + variable.Value);
            }
            arguments.Add("-f");
            arguments.Add("-");

            var start = new ProcessStartInfo(FindPsql(), string.Join(" ", arguments.Select(Quote)))
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = Utf8,
                StandardErrorEncoding = Utf8,
            };
            // libpq reads PGPASSWORD as ANSI text, while the server holds the UTF-8 bytes of the password.
            start.EnvironmentVariables["PGPASSWORD"] = Encoding.Default.GetString(Utf8.GetBytes(_password));
            start.EnvironmentVariables["PGCLIENTENCODING"] = "UTF8";
            start.EnvironmentVariables["PGCONNECT_TIMEOUT"] = "5";
            return start;
        }

        internal bool DatabaseExists(string name)
        {
            return Run("postgres", "SELECT count(*) FROM pg_database WHERE datname = :'name';",
                new Dictionary<string, string> { { "name", name } }) == "1";
        }

        internal static string FindRepositoryRoot()
        {
            string start = Path.GetDirectoryName(typeof(PsqlClient).Assembly.Location);
            var directory = new DirectoryInfo(start);
            while (directory != null && !File.Exists(Path.Combine(directory.FullName, "Workshop.sln")))
            {
                directory = directory.Parent;
            }
            if (directory == null)
            {
                throw new HarnessException("Workshop.sln was not found above " + start + ".");
            }
            return directory.FullName;
        }

        private static string Setting(string variable, string fallback)
        {
            string value = Environment.GetEnvironmentVariable(variable);
            return string.IsNullOrEmpty(value) ? fallback : value;
        }

        // The process environment first, else the git-ignored .env, read as Import-DotEnv in tools/dev-setup.ps1 does.
        private static string ReadPassword(string variable)
        {
            string value = Environment.GetEnvironmentVariable(variable);
            if (!string.IsNullOrEmpty(value))
            {
                return value;
            }
            string path = Path.Combine(FindRepositoryRoot(), ".env");
            foreach (string raw in File.Exists(path) ? File.ReadAllLines(path) : new string[0])
            {
                string line = raw.Trim();
                int equals = line.IndexOf('=');
                if (line.StartsWith("#", StringComparison.Ordinal) || equals < 1
                    || !string.Equals(line.Substring(0, equals).Trim(), variable, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                value = line.Substring(equals + 1).Trim();
                if (value.Length >= 2 && (value[0] == '"' || value[0] == '\'') && value[value.Length - 1] == value[0])
                {
                    value = value.Substring(1, value.Length - 2);
                }
                if (value.Length > 0)
                {
                    return value;
                }
            }
            throw new HarnessException(variable + " is set neither in the environment nor in .env.");
        }

        private static string FindPsql()
        {
            var folders = (Environment.GetEnvironmentVariable("PATH") ?? string.Empty)
                .Split(Path.PathSeparator)
                .Select(folder => folder.Trim().Trim('"'))
                .Where(folder => folder.Length > 0)
                .ToList();
            // In an x86 process ProgramFiles is the x86 folder, so the 64-bit folder comes first.
            foreach (string variable in new[] { "ProgramW6432", "ProgramFiles" })
            {
                string programFiles = Environment.GetEnvironmentVariable(variable);
                if (!string.IsNullOrEmpty(programFiles))
                {
                    folders.Add(Path.Combine(programFiles, "PostgreSQL", "18", "bin"));
                }
            }
            string found = folders.Select(folder => Path.Combine(folder, "psql.exe")).FirstOrDefault(File.Exists);
            if (found == null)
            {
                throw new HarnessException("psql.exe was not found on PATH or under PostgreSQL\\18\\bin.");
            }
            return found;
        }

        private sealed class HeldSession : IDisposable
        {
            private readonly Process _process;

            internal HeldSession(Process process)
            {
                _process = process;
            }

            public void Dispose()
            {
                if (!_process.HasExited)
                {
                    _process.StandardInput.Close();
                    if (!_process.WaitForExit(TimeoutMilliseconds))
                    {
                        _process.Kill();
                    }
                }
                _process.Dispose();
            }
        }

        // Windows command-line quoting: backslashes are doubled only before a quote.
        internal static string Quote(string argument)
        {
            var quoted = new StringBuilder("\"");
            int backslashes = 0;
            foreach (char c in argument)
            {
                if (c == '\\')
                {
                    backslashes++;
                    continue;
                }
                quoted.Append('\\', c == '"' ? (backslashes * 2) + 1 : backslashes).Append(c);
                backslashes = 0;
            }
            return quoted.Append('\\', backslashes * 2).Append('"').ToString();
        }
    }
}
