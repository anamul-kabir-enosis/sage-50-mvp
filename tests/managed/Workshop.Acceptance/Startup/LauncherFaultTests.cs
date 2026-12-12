using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace Workshop.Acceptance.Startup
{
    [TestFixture]
    [Category("UI")]
    public class LauncherFaultTests
    {
        private static IDictionary<string, string> Faults(string value)
        {
            return new Dictionary<string, string> { { "WSA_FAULTS", value } };
        }

        [Test]
        [Description("US1-AC4")]
        public void Launcher_UnhandledErrorFault_LogsExceptionAndExitsNonZero()
        {
            using (var session = LauncherSession.Start("Debug", null, Faults("launcher.unhandled_error:throw")))
            {
                int code = session.WaitForExitCode(TimeSpan.FromSeconds(15));
                Assert.That(code, Is.Not.EqualTo(0), "RED: exit code is 0");
                Assert.That(session.TryGetLogPath(), Is.Not.Null, "RED: no launcher log file");
                Assert.That(session.ReadLog(), Does.Contain("InvalidOperationException"), "RED: exception not logged");
            }
        }

        [Test]
        [Description("US1-AC7")]
        public void Launcher_LogFolderUnavailable_ReportsToDebugOutputAndStarts()
        {
            using (var listener = new DebugOutputListener())
            using (var session = LauncherSession.Start("Debug", null, Faults("launcher.log_folder_unavailable:fail")))
            {
                var window = session.TryGetMainWindow(TimeSpan.FromSeconds(15));
                Assert.That(window, Is.Not.Null, "RED: the main window did not appear");
                Assert.That(window.Title, Is.EqualTo(StartupShellTests.NoCompanyTitle), "RED: wrong main window title");
                Assert.That(listener.WaitFor(session.ProcessId, "log folder unavailable", TimeSpan.FromSeconds(10)), Is.True,
                    "RED: no 'log folder unavailable' debug output");
            }
        }

        [Test]
        [Description("US1-AC10")]
        public void Launcher_ShellStartFailure_ExitsWithShellCode()
        {
            using (var session = LauncherSession.Start("Debug", null, Faults("shell.start_failure:fail")))
            {
                int code = session.WaitForExitCode(TimeSpan.FromSeconds(15));
                Assert.That(code, Is.EqualTo(10), "RED: exit code is not 10");
                Assert.That(session.ReadLog(), Does.Contain("shell-exit code=10"), "RED: shell failure code not logged");
            }
        }
    }
}
