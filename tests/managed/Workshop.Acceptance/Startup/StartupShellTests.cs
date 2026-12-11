using System;
using System.Linq;
using FlaUI.Core.AutomationElements;
using NUnit.Framework;

namespace Workshop.Acceptance.Startup
{
    [TestFixture]
    [Category("UI")]
    public class StartupShellTests
    {
        internal const string NoCompanyTitle = "Workshop Accounting \u2014 No company";

        [Test]
        [Description("US1-AC1")]
        public void Shell_LaunchWithNoCompany_TitleIsNoCompany()
        {
            using (var session = LauncherSession.Start("Debug", null, null))
            {
                var window = session.TryGetMainWindow(TimeSpan.FromSeconds(15));
                Assert.That(window, Is.Not.Null, "RED: the main window did not appear");
                Assert.That(window.Title, Is.EqualTo(NoCompanyTitle), "RED: wrong main window title");
            }
        }

        [Test]
        [Description("US1-AC8")]
        public void Shell_LaunchWithNoCompany_StatusBarShowsNoCompany()
        {
            using (var session = LauncherSession.Start("Debug", null, null))
            {
                var window = session.TryGetMainWindow(TimeSpan.FromSeconds(15));
                Assert.That(window, Is.Not.Null, "RED: the main window did not appear");
                var bar = window.FindFirstDescendant(cf => cf.ByClassName("msctls_statusbar32"));
                Assert.That(bar, Is.Not.Null, "RED: the main window has no status bar");
                var panes = StatusBarReader.ReadPanes(bar.Properties.NativeWindowHandle.Value);
                Assert.That(panes, Is.Not.Empty, "RED: the status bar has no panes");
                Assert.That(panes[0], Is.EqualTo("No company"), "RED: status bar pane 0 does not show 'No company'");
            }
        }

        [Test]
        [Description("US1-AC3")]
        public void Shell_CloseMainWindow_ProcessExitsWithCodeZero()
        {
            using (var session = LauncherSession.Start("Debug", null, null))
            {
                var window = session.TryGetMainWindow(TimeSpan.FromSeconds(15));
                Assert.That(window, Is.Not.Null, "RED: the main window did not appear");
                Assert.That(session.CloseMainWindow(), Is.True);
                Assert.That(session.WaitForExitCode(TimeSpan.FromSeconds(15)), Is.EqualTo(0), "RED: exit code is not 0");
            }
        }

        [Test]
        [Description("US1-AC9")]
        public void Shell_CloseMainWindow_LogsNoFirstChanceExceptions()
        {
            using (var session = LauncherSession.Start("Debug", null, null))
            {
                var window = session.TryGetMainWindow(TimeSpan.FromSeconds(15));
                Assert.That(window, Is.Not.Null, "RED: the main window did not appear");
                Assert.That(session.WaitForLogContains("main-window-shown", TimeSpan.FromSeconds(10)), Is.True,
                    "RED: no main-window-shown line in the launcher log");
                session.CloseMainWindow();
                session.WaitForExitCode(TimeSpan.FromSeconds(15));
                string log = session.ReadLog();
                Assert.That(log, Does.Not.Contain("first-chance"), "RED: first-chance exceptions logged:\n" + log);
            }
        }
    }
}
