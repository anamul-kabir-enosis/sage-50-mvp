using System;
using System.Collections.Generic;
using FlaUI.Core.Definitions;
using NUnit.Framework;

namespace Workshop.Acceptance.Startup
{
    /// <summary>Runs with -Configuration Release against out/Release.</summary>
    [TestFixture]
    [Category("UI")]
    public class StartupReleaseTests
    {
        [Test]
        [Description("US2-AC5")]
        public void Release_InspectMenus_NoDiagnosticsCommand()
        {
            using (var session = LauncherSession.Start("Release", null, null))
            {
                var main = session.TryGetMainWindow(TimeSpan.FromSeconds(15));
                Assert.That(main, Is.Not.Null, "RED: the Release main window did not appear");
                Assert.That(main.FindFirstDescendant(cf => cf.ByName("Company")), Is.Not.Null, "the menu bar is not readable");
                Assert.That(main.FindFirstDescendant(cf => cf.ByName("Diagnostics")), Is.Null, "RED: a Diagnostics menu exists in Release");
                Assert.That(main.FindFirstDescendant(cf => cf.ByName("Hello").And(cf.ByControlType(ControlType.MenuItem))), Is.Null,
                    "RED: a Hello command exists in Release");
            }
        }

        [Test]
        [Description("FR-009")]
        public void Release_SelfTestArgument_LogsUnknownArgumentWarningAndRunsNoSelfTest()
        {
            using (var session = LauncherSession.Start("Release", new[] { "--diagnostics-selftest" }, null))
            {
                var main = session.TryGetMainWindow(TimeSpan.FromSeconds(15));
                Assert.That(main, Is.Not.Null, "RED: the Release main window did not appear");
                Assert.That(session.WaitForLogContains("--diagnostics-selftest", TimeSpan.FromSeconds(10)), Is.True,
                    "RED: no warning naming --diagnostics-selftest");
                string warning = Array.Find(session.ReadLog().Split('\n'), l => l.Contains("--diagnostics-selftest"));
                Assert.That(warning, Does.Contain("WARN").And.Contain("unknown argument"), "RED: not an unknown-argument warning");
                System.Threading.Thread.Sleep(1500);
                Assert.That(session.HasExited, Is.False, "RED: the launcher exited, so a self-test ran");
                Assert.That(session.ReadLog(), Does.Not.Contain("selftest round-trip"), "RED: a self-test line was logged in Release");
            }
        }

        [Test]
        [Description("FR-017")]
        public void Release_WsaFaultsSet_IsIgnored()
        {
            var faults = new Dictionary<string, string> { { "WSA_FAULTS", "launcher.unhandled_error:throw,shell.start_failure:fail" } };
            using (var session = LauncherSession.Start("Release", null, faults))
            {
                var main = session.TryGetMainWindow(TimeSpan.FromSeconds(15));
                Assert.That(main, Is.Not.Null, "RED: the Release launcher honoured WSA_FAULTS (no main window)");
                Assert.That(main.Title, Is.EqualTo(StartupShellTests.NoCompanyTitle));
                Assert.That(session.CloseMainWindow(), Is.True);
                Assert.That(session.WaitForExitCode(TimeSpan.FromSeconds(15)), Is.EqualTo(0), "RED: exit code is not 0");
            }
        }
    }
}
