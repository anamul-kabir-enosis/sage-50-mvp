using System;
using NUnit.Framework;

namespace Workshop.Acceptance.Startup
{
    [TestFixture]
    [Category("UI")]
    public class StartupArgumentsTests
    {
        [Test]
        [Description("US1-AC5")]
        public void Shell_CompanyArgument_TitleStillNoCompany()
        {
            using (var session = LauncherSession.Start("Debug", new[] { "--company", "ALDER" }, null))
            {
                var window = session.TryGetMainWindow(TimeSpan.FromSeconds(15));
                Assert.That(window, Is.Not.Null, "RED: the main window did not appear");
                Assert.That(window.Title, Is.EqualTo(StartupShellTests.NoCompanyTitle), "RED: wrong main window title");
            }
        }

        [Test]
        [Description("US1-AC6")]
        public void Launcher_UnknownArgument_LogsWarningAndKeepsRunning()
        {
            using (var session = LauncherSession.Start("Debug", new[] { "--bogus" }, null))
            {
                var window = session.TryGetMainWindow(TimeSpan.FromSeconds(15));
                Assert.That(window, Is.Not.Null, "RED: the main window did not appear");
                Assert.That(window.Title, Is.EqualTo(StartupShellTests.NoCompanyTitle), "RED: wrong main window title");
                Assert.That(session.WaitForLogContains("--bogus", TimeSpan.FromSeconds(10)), Is.True, "RED: no warning naming --bogus");
                string warning = Array.Find(session.ReadLog().Split('\n'), l => l.Contains("--bogus"));
                Assert.That(warning, Does.Contain("WARN"), "RED: the --bogus line is not a warning");
                Assert.That(session.HasExited, Is.False);
            }
        }
    }
}
