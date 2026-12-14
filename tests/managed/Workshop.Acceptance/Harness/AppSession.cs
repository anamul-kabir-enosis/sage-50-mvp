using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using FlaUI.UIA3;

namespace Workshop.Acceptance.Harness
{
    /// <summary>One running instance of the application, started by a <see cref="CheckScope"/>.</summary>
    public sealed class AppSession
    {
        private static readonly TimeSpan Limit = TimeSpan.FromSeconds(15);

        private readonly Process _process;
        private readonly DateTime _startedUtc;
        private UIA3Automation _automation;
        private bool _ended;
        private int _exitCode;

        private AppSession(Process process, DateTime startedUtc)
        {
            _process = process;
            _startedUtc = startedUtc;
            ProcessId = process.Id;
        }

        /// <summary>The process ID of the instance.</summary>
        public int ProcessId { get; }

        /// <summary>Whether the instance has ended.</summary>
        public bool HasExited => _ended || _process.HasExited;

        /// <summary>The folder of the test assembly, which also holds the application under test.</summary>
        internal static string OutputFolder =>
            Path.GetDirectoryName(new Uri(typeof(AppSession).Assembly.CodeBase).LocalPath);

        private UIA3Automation Automation => _automation ?? (_automation = new UIA3Automation());

        internal static AppSession Start(IEnumerable<string> args, IDictionary<string, string> environment)
        {
            string folder = OutputFolder;
            var startInfo = new ProcessStartInfo(Path.Combine(folder, "Workshop.Launcher.exe"))
            {
                UseShellExecute = false,
                WorkingDirectory = folder,
                Arguments = string.Join(" ", (args ?? Enumerable.Empty<string>()).Select(Quote)),
            };
            // A check states its own faults; one left in the developer's shell must not reach the application.
            startInfo.EnvironmentVariables.Remove("WSA_FAULTS");
#if DEBUG
            startInfo.EnvironmentVariables["PATH"] = DebugRuntimeDirectories.Value + startInfo.EnvironmentVariables["PATH"];
#endif
            if (environment != null)
            {
                foreach (var pair in environment)
                {
                    startInfo.EnvironmentVariables[pair.Key] = pair.Value;
                }
            }

            DateTime startedUtc = DateTime.UtcNow;
            return new AppSession(Process.Start(startInfo), startedUtc);
        }

        /// <summary>Waits for the main window of this instance.</summary>
        public MainWindow WaitForMainWindow()
        {
            var window = WaitFor(FindMainWindow, "the main window");
            return new MainWindow(this, window);
        }

        /// <summary>Asks the instance to close.</summary>
        public void RequestClose()
        {
            if (HasExited)
            {
                return;
            }

            _process.Refresh();
            if (!_process.CloseMainWindow())
            {
                throw new HarnessException("The close request could not be sent to instance " + ProcessId
                    + ": it has no enabled main window.");
            }
        }

        /// <summary>Waits for the instance to end and returns its exit code.</summary>
        public int WaitForExit()
        {
            if (_ended)
            {
                return _exitCode;
            }

            if (!_process.WaitForExit((int)Limit.TotalMilliseconds))
            {
                throw new HarnessException("Instance " + ProcessId + " did not exit within " + Limit.TotalSeconds + " s.");
            }

            return _process.ExitCode;
        }

        /// <summary>The application log of this instance.</summary>
        public string ReadLog()
        {
            string folder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "WorkshopAccounting", "logs");
            if (!Directory.Exists(folder))
            {
                return string.Empty;
            }

            // The write time separates this instance from an older one that had the same process ID.
            string path = Directory.GetFiles(folder, "launcher-*-" + ProcessId + ".log")
                .Where(f => File.GetLastWriteTimeUtc(f) >= _startedUtc.AddSeconds(-1))
                .OrderByDescending(f => f)
                .FirstOrDefault();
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

        /// <summary>The windows of this instance, including owned windows, which UI Automation lists under their owner.</summary>
        internal IReadOnlyList<AutomationElement> Windows()
        {
            var windows = Automation.GetDesktop().FindAllChildren(cf => cf.ByProcessId(ProcessId)).ToList();
            for (int index = 0; index < windows.Count; index++)
            {
                windows.AddRange(windows[index].FindAllChildren(cf => cf.ByControlType(ControlType.Window)));
            }

            return windows;
        }

        /// <summary>Polls until the probe returns a value; throws when the time runs out or the instance ends.</summary>
        internal T WaitFor<T>(Func<T> probe, string what)
            where T : class
        {
            var watch = Stopwatch.StartNew();
            Exception last = null;
            while (true)
            {
                if (HasExited)
                {
                    throw new HarnessException("Instance " + ProcessId + " exited with code " + WaitForExit()
                        + " while the check waited for " + what + ".", last);
                }

                try
                {
                    T found = probe();
                    if (found != null)
                    {
                        return found;
                    }
                }
                catch (Exception e) when (!(e is HarnessException))
                {
                    // the window tree is changing; retry until the time runs out
                    last = e;
                }

                if (watch.Elapsed >= Limit)
                {
                    throw new HarnessException("Instance " + ProcessId + ": no " + what + " within " + Limit.TotalSeconds + " s.", last);
                }

                Thread.Sleep(100);
            }
        }

        /// <summary>Ends this instance, and no other process, when it is still running.</summary>
        internal void End()
        {
            if (_ended)
            {
                return;
            }

            try
            {
                if (!_process.HasExited)
                {
                    try
                    {
                        _process.Kill();
                    }
                    catch (Exception e) when (e is InvalidOperationException || e is System.ComponentModel.Win32Exception)
                    {
                        // it ended between the check and the kill
                    }
                }

                if (!_process.WaitForExit((int)Limit.TotalMilliseconds))
                {
                    throw new HarnessException("Instance " + ProcessId + " could not be ended.");
                }

                _exitCode = _process.ExitCode;
                _ended = true;
            }
            finally
            {
                _automation?.Dispose();
                _automation = null;
                if (_ended)
                {
                    _process.Dispose();
                }
            }
        }

        private AutomationElement FindMainWindow()
        {
            _process.Refresh();
            IntPtr handle = _process.MainWindowHandle;
            if (handle == IntPtr.Zero)
            {
                return null;
            }

            var window = Automation.FromHandle(handle);
            return window.Properties.ClassName.ValueOrDefault == "#32770" ? null : window;
        }

        private static string Quote(string argument)
        {
            return argument.IndexOfAny(new[] { ' ', '\t', '"' }) < 0 ? argument : "\"" + argument.Replace("\"", "\\\"") + "\"";
        }

#if DEBUG
        // The Debug shell links the debug MFC and CRT DLLs; they live in the Visual Studio redist folder, not on PATH.
        private static readonly Lazy<string> DebugRuntimeDirectories = new Lazy<string>(FindDebugRuntimeDirectories);

        private static string FindDebugRuntimeDirectories()
        {
            string programFiles = Environment.GetEnvironmentVariable("ProgramFiles(x86)") ?? @"C:\Program Files (x86)";
            string vsRoot = Path.Combine(programFiles, "Microsoft Visual Studio");
            var found = new StringBuilder();
            if (Directory.Exists(vsRoot))
            {
                foreach (string directory in Directory.GetDirectories(vsRoot, "x86", SearchOption.AllDirectories))
                {
                    string parent = Path.GetFileName(Path.GetDirectoryName(directory) ?? string.Empty);
                    if (parent == "debug_nonredist" && directory.Contains("14.29"))
                    {
                        foreach (string runtime in Directory.GetDirectories(directory, "Microsoft.VC142.Debug*"))
                        {
                            found.Append(runtime).Append(Path.PathSeparator);
                        }
                    }
                }
            }

            return found.ToString();
        }
#endif
    }
}
