using System;
using System.Diagnostics;
using NUnit.Framework;

namespace Workshop.Acceptance.Startup
{
    [TestFixture]
    [Category("UI")]
    public class SelfTestTests
    {
        [Test]
        [Description("US2-AC6")]
        public void SelfTest_Launch_RoundTripPassesAndExitsZero()
        {
            var clock = Stopwatch.StartNew();
            using (var session = LauncherSession.Start("Debug", new[] { "--diagnostics-selftest" }, null))
            {
                int code = session.WaitForExitCode(TimeSpan.FromSeconds(15));
                clock.Stop();
                string log = session.ReadLog();
                Assert.That(log, Does.Contain("selftest round-trip passed"), "RED: no 'selftest round-trip passed' line in the log:\n" + log);
                Assert.That(code, Is.EqualTo(0), "RED: exit code is not 0");
                Assert.That(clock.Elapsed, Is.LessThan(TimeSpan.FromSeconds(5)), "RED: the self-test took 5 s or more (SC-005)");
            }
        }
    }
}
