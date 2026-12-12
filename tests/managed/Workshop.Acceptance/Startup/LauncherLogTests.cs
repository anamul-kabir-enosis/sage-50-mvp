using System;
using System.Linq;
using NUnit.Framework;

namespace Workshop.Acceptance.Startup
{
    [TestFixture]
    [Category("UI")]
    public class LauncherLogTests
    {
        [Test]
        [Description("US1-AC2")]
        public void Launcher_Launch_LogsStaBeforeMainWindowShown()
        {
            using (var session = LauncherSession.Start("Debug", null, null))
            {
                Assert.That(session.WaitForLogContains("main-window-shown", TimeSpan.FromSeconds(15)), Is.True,
                    "RED: no main-window-shown line in the launcher log");
                string[] lines = session.ReadLog().Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                int sta = Array.FindIndex(lines, l => l.Contains("apartment STA"));
                int shown = Array.FindIndex(lines, l => l.Contains("main-window-shown"));
                Assert.That(sta, Is.GreaterThanOrEqualTo(0), "RED: no 'apartment STA' line");
                Assert.That(sta, Is.LessThan(shown), "RED: STA line is not before main-window-shown");
                DateTime staTime = DateTime.Parse(lines[sta].Split(' ')[0], null, System.Globalization.DateTimeStyles.RoundtripKind);
                DateTime shownTime = DateTime.Parse(lines[shown].Split(' ')[0], null, System.Globalization.DateTimeStyles.RoundtripKind);
                Assert.That(staTime, Is.LessThanOrEqualTo(shownTime));
            }
        }
    }
}
