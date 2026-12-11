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
        private readonly UIA3Automation _automation = new UIA3Automation();

        private ShellTestHost(Process process)
        {
            _process = process;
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
                if (!_process.HasExited)
                {
                    using (var kill = Process.Start(new ProcessStartInfo("taskkill", "/T /F /PID " + _process.Id)
                    {
                        UseShellExecute = false,
                        CreateNoWindow = true,
                    }))
                    {
                        kill?.WaitForExit(5000);
                    }
                }
            }
            finally
            {
                _process.Dispose();
                _automation.Dispose();
            }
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
