using System;
using System.Diagnostics;
using System.IO;
using FlaUI.Core;
using FlaUI.Core.AutomationElements;
using FlaUI.UIA3;

namespace Workshop.Acceptance.Shell
{
    /// <summary>
    /// Hosts the MFC shell in a 32-bit rundll32 through the Debug-only WsShell_TestHost export
    /// (contracts/shell-test-host.md) and exposes its main window to FlaUI.
    /// </summary>
    internal sealed class ShellTestHost : IDisposable
    {
        private readonly Process _process;
        private readonly int _processId;
        private readonly UIA3Automation _automation = new UIA3Automation();

        private ShellTestHost(Process process)
        {
            _process = process;
            _processId = process.Id;
        }

        /// <summary>Starts the shell host from out\Debug and returns it.</summary>
        internal static ShellTestHost Start()
        {
            string root = FindRepositoryRoot();
            string shellDll = Path.Combine(root, "out", "Debug", "Workshop.Shell.dll");
            string rundll32 = Path.Combine(Environment.GetEnvironmentVariable("WINDIR") ?? @"C:\Windows", "SysWOW64", "rundll32.exe");

            var startInfo = new ProcessStartInfo(rundll32, "\"" + shellDll + "\",WsShell_TestHost")
            {
                UseShellExecute = false,
                WorkingDirectory = Path.Combine(root, "out", "Debug"),
            };
            startInfo.EnvironmentVariables["PATH"] = DebugRuntimeDirectories.Value + startInfo.EnvironmentVariables["PATH"];
            return new ShellTestHost(Process.Start(startInfo));
        }

        /// <summary>Waits for the shell main window; returns null when it does not appear in time.</summary>
        internal Window TryGetMainWindow(TimeSpan timeout)
        {
            var deadline = DateTime.UtcNow + timeout;
            while (DateTime.UtcNow < deadline && !_process.HasExited)
            {
                try
                {
                    var app = Application.Attach(_process);
                    var window = app.GetMainWindow(_automation, TimeSpan.FromMilliseconds(500));
                    if (window != null)
                    {
                        return window;
                    }
                }
                catch (Exception)
                {
                    // the process is still starting; retry until the deadline
                }
            }
            return null;
        }

        public void Dispose()
        {
            try
            {
                using (var kill = Process.Start(new ProcessStartInfo("taskkill", "/T /F /PID " + _processId)
                {
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                }))
                {
                    kill?.WaitForExit(5000);
                }
            }
            finally
            {
                _automation.Dispose();
            }
        }

        // The Debug shell links the debug MFC and CRT DLLs; they live in the Visual Studio redist folder, not on PATH.
        private static readonly Lazy<string> DebugRuntimeDirectories = new Lazy<string>(FindDebugRuntimeDirectories);

        private static string FindDebugRuntimeDirectories()
        {
            string programFiles = Environment.GetEnvironmentVariable("ProgramFiles(x86)") ?? @"C:\Program Files (x86)";
            string vsRoot = Path.Combine(programFiles, "Microsoft Visual Studio");
            var found = new System.Text.StringBuilder();
            if (Directory.Exists(vsRoot))
            {
                foreach (string dir in Directory.GetDirectories(vsRoot, "x86", SearchOption.AllDirectories))
                {
                    string name = Path.GetFileName(Path.GetDirectoryName(dir) ?? string.Empty);
                    if (name == "debug_nonredist" && dir.Contains("14.29"))
                    {
                        foreach (string runtime in Directory.GetDirectories(dir, "Microsoft.VC142.Debug*"))
                        {
                            found.Append(runtime).Append(Path.PathSeparator);
                        }
                    }
                }
            }
            return found.ToString();
        }

        private static string FindRepositoryRoot()
        {
            var directory = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
            while (directory != null && !File.Exists(Path.Combine(directory.FullName, "Workshop.sln")))
            {
                directory = directory.Parent;
            }
            if (directory == null)
            {
                throw new InvalidOperationException("Workshop.sln was not found above " + AppDomain.CurrentDomain.BaseDirectory);
            }
            return directory.FullName;
        }
    }
}
