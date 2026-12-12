using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;

namespace Workshop.Data.Tests.Proof
{
    /// <summary>
    /// Test support: obtains the native ADO row by running NativeProofExport of Workshop.Native.Tests.dll in a child
    /// x86 vstest process. Removable when WSA-03 exposes the read through the bridge (contract change CC-4).
    /// </summary>
    internal sealed class NativeProofRowProcessReader
    {
        private const string ExchangeVariable = "WSA_PROOF_EXCHANGE_FILE";
        private const string LinePrefix = "WSA-PROOF|";
        private const int TimeoutMilliseconds = 120000;

        public string ReadLine()
        {
            var vstest = FindVsTest();
            var outputDirectory = Path.GetDirectoryName(typeof(NativeProofRowProcessReader).Assembly.Location);
            var nativeTests = Path.Combine(outputDirectory, "Workshop.Native.Tests.dll");
            if (!File.Exists(nativeTests))
            {
                throw new InvalidOperationException("Workshop.Native.Tests.dll is missing in " + outputDirectory + ". Build the solution (Debug|x86) first.");
            }

            var exchange = Path.GetTempFileName();
            try
            {
                var output = new StringBuilder();
                var exitCode = RunProcess(vstest, "\"" + nativeTests + "\" /Platform:x86 /TestCaseFilter:Name=NativeProofExport", exchange, output);
                var line = File.ReadAllLines(exchange).FirstOrDefault(l => l.StartsWith(LinePrefix, StringComparison.Ordinal));
                if (exitCode != 0 || line == null)
                {
                    throw new InvalidOperationException("The native proof row read failed (vstest exit code " + exitCode + "): " + Tail(output.ToString()));
                }

                return line;
            }
            finally
            {
                File.Delete(exchange);
            }
        }

        private static int RunProcess(string vstest, string arguments, string exchange, StringBuilder output)
        {
            var start = new ProcessStartInfo(vstest, arguments)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                WorkingDirectory = Path.GetTempPath()
            };
            start.EnvironmentVariables[ExchangeVariable] = exchange;

            using (var process = new Process { StartInfo = start })
            {
                DataReceivedEventHandler collect = (sender, e) =>
                {
                    lock (output)
                    {
                        output.AppendLine(e.Data);
                    }
                };
                process.OutputDataReceived += collect;
                process.ErrorDataReceived += collect;
                process.Start();
                process.BeginOutputReadLine();
                process.BeginErrorReadLine();
                if (!process.WaitForExit(TimeoutMilliseconds))
                {
                    process.Kill();
                    throw new TimeoutException("The native proof row read did not finish within " + (TimeoutMilliseconds / 1000) + " seconds.");
                }

                process.WaitForExit();
                return process.ExitCode;
            }
        }

        private static string FindVsTest()
        {
            var configured = Environment.GetEnvironmentVariable("WSA_VSTEST_PATH");
            if (!string.IsNullOrEmpty(configured))
            {
                return configured;
            }

            var vswhere = Path.Combine(Environment.GetEnvironmentVariable("ProgramFiles(x86)") ?? string.Empty, @"Microsoft Visual Studio\Installer\vswhere.exe");
            if (File.Exists(vswhere))
            {
                var start = new ProcessStartInfo(vswhere, @"-products * -find **\vstest.console.exe")
                {
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true
                };
                using (var process = Process.Start(start))
                {
                    var found = process.StandardOutput.ReadToEnd()
                        .Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                        .FirstOrDefault(File.Exists);
                    process.WaitForExit();
                    if (found != null)
                    {
                        return found;
                    }
                }
            }

            throw new InvalidOperationException("vstest.console.exe was not found. Set WSA_VSTEST_PATH.");
        }

        private static string Tail(string text)
        {
            var password = Environment.GetEnvironmentVariable("WSA_APP_PASSWORD");
            var safe = Workshop.Data.Connections.NpgsqlConnectionFactory.Redact(text, password);
            return safe.Length <= 4000 ? safe : safe.Substring(safe.Length - 4000);
        }
    }
}
