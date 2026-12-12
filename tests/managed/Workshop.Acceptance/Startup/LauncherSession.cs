using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using FlaUI.Core;
using FlaUI.Core.AutomationElements;
using FlaUI.UIA3;

namespace Workshop.Acceptance.Startup
{
    /// <summary>
    /// Starts Workshop.Launcher.exe as its own process with arguments and environment (including WSA_FAULTS),
    /// captures the exit code and the launcher log path, and kills only its own process tree on disposal.
    /// Callers run under the desktop UI lock (Invoke-UiLock.ps1).
    /// </summary>
    internal sealed class LauncherSession : IDisposable
    {
        private readonly Process _process;
        private readonly DateTime _startedUtc;
        private UIA3Automation _automation;

        private LauncherSession(Process process)
        {
            _process = process;
            _startedUtc = DateTime.UtcNow;
        }

        internal static LauncherSession Start(string configuration, IEnumerable<string> args, IDictionary<string, string> environment)
        {
            string root = FindRepositoryRoot();
            string outDir = Path.Combine(root, "out", configuration);
            var startInfo = new ProcessStartInfo(Path.Combine(outDir, "Workshop.Launcher.exe"))
            {
                UseShellExecute = false,
                WorkingDirectory = outDir,
                Arguments = string.Join(" ", (args ?? Enumerable.Empty<string>()).Select(Quote)),
            };
            startInfo.EnvironmentVariables.Remove("WSA_FAULTS");
            if (configuration == "Debug")
            {
                startInfo.EnvironmentVariables["PATH"] = DebugRuntimeDirectories.Value + startInfo.EnvironmentVariables["PATH"];
            }
            if (environment != null)
            {
                foreach (var pair in environment)
                {
                    startInfo.EnvironmentVariables[pair.Key] = pair.Value;
                }
            }
            return new LauncherSession(Process.Start(startInfo));
        }

        internal int ProcessId => _process.Id;

        internal bool HasExited => _process.HasExited;

        /// <summary>The process exit code; waits up to the timeout and throws when the process is still running.</summary>
        internal int WaitForExitCode(TimeSpan timeout)
        {
            if (!_process.WaitForExit((int)timeout.TotalMilliseconds))
            {
                throw new TimeoutException("Workshop.Launcher.exe did not exit within " + timeout);
            }
            return _process.ExitCode;
        }

        /// <summary>Asks the main window to close (WM_CLOSE) and returns whether the request was sent.</summary>
        internal bool CloseMainWindow()
        {
            return _process.CloseMainWindow();
        }

        /// <summary>The launcher log of this process (launcher-&lt;ts&gt;-&lt;pid&gt;.log), or null when there is none yet.</summary>
        internal string TryGetLogPath()
        {
            string folder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "WorkshopAccounting", "logs");
            if (!Directory.Exists(folder))
            {
                return null;
            }
            return Directory.GetFiles(folder, "launcher-*-" + _process.Id + ".log")
                .Where(f => File.GetLastWriteTimeUtc(f) >= _startedUtc.AddSeconds(-1))
                .OrderByDescending(f => f)
                .FirstOrDefault();
        }

        internal string ReadLog()
        {
            string path = TryGetLogPath();
            if (path == null)
            {
                return string.Empty;
            }
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            using (var reader = new StreamReader(stream, Encoding.UTF8))
            {
                return reader.ReadToEnd();
            }
        }

        /// <summary>Waits for the launcher main window; returns null when it does not appear in time.</summary>
        internal Window TryGetMainWindow(TimeSpan timeout)
        {
            if (_automation == null)
            {
                _automation = new UIA3Automation();
            }
            var deadline = DateTime.UtcNow + timeout;
            while (DateTime.UtcNow < deadline && !_process.HasExited)
            {
                try
                {
                    var app = Application.Attach(_process.Id);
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
                Thread.Sleep(100);
            }
            return null;
        }

        /// <summary>Polls the launcher log until it contains the text; returns false on timeout.</summary>
        internal bool WaitForLogContains(string text, TimeSpan timeout)
        {
            var deadline = DateTime.UtcNow + timeout;
            while (DateTime.UtcNow < deadline)
            {
                if (ReadLog().Contains(text))
                {
                    return true;
                }
                Thread.Sleep(100);
            }
            return false;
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
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                    }))
                    {
                        kill?.WaitForExit(5000);
                    }
                }
            }
            finally
            {
                _automation?.Dispose();
                _process.Dispose();
            }
        }

        private static string Quote(string argument)
        {
            return argument.IndexOfAny(new[] { ' ', '\t', '"' }) < 0 ? argument : "\"" + argument.Replace("\"", "\\\"") + "\"";
        }

        // The Debug shell links the debug MFC and CRT DLLs; they live in the Visual Studio redist folder, not on PATH.
        private static readonly Lazy<string> DebugRuntimeDirectories = new Lazy<string>(FindDebugRuntimeDirectories);

        private static string FindDebugRuntimeDirectories()
        {
            string programFiles = Environment.GetEnvironmentVariable("ProgramFiles(x86)") ?? @"C:\Program Files (x86)";
            string vsRoot = Path.Combine(programFiles, "Microsoft Visual Studio");
            var found = new StringBuilder();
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
