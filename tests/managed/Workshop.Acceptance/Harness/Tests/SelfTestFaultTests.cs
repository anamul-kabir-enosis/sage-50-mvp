#if DEBUG && WSA_TEST_HOOKS
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Workshop.Acceptance.Harness.Tests
{
    /// <summary>The Diagnostics self-test under fault settings; started from the command line, it needs no input.</summary>
    [TestFixture]
    [Category("UI")]
    public class SelfTestFaultTests : AcceptanceCheck
    {
        private AppSession StartSelfTest(string faults)
        {
            var application = Scope.Launch(
                new[] { "--diagnostics-selftest" }, new Dictionary<string, string> { { "WSA_FAULTS", faults } });
            Assert.That(application.ProcessId, Is.GreaterThan(0), "RED: the application was not started");
            return application;
        }

        /// <summary>A setting that names no valid fault changes nothing.</summary>
        [Test]
        [Description("US2-AC5")]
        public void SelfTest_UnknownOrMalformedFaults_Passes()
        {
            var application = StartSelfTest(
                "no.such.point:fail,diag.selftest,diag.selftest:explode,diag.selftest:delay:abc,diag.selftest:block:");

            Assert.That(application.WaitForExit(), Is.EqualTo(0), "the self-test did not pass");
            Assert.That(application.ReadLog(), Does.Contain("selftest round-trip passed"), "no passed line in the log");
        }

        /// <summary>The 4000 ms watchdog ends a blocked self-test before the block reports its code.</summary>
        [Test]
        [Description("US2-AC8")]
        public void SelfTest_BlockOutlastsWatchdog_ExitsTwelveWithoutInjectedCode()
        {
            var application = StartSelfTest("diag.selftest:block:wsa07_never");

            // WaitForExit gives up after 15 s, the limit of the scenario.
            Assert.That(application.WaitForExit(), Is.EqualTo(12), "RED: the blocked self-test did not end with 12");

            string log = application.ReadLog();
            Assert.That(log, Does.Contain("watchdog timeout"), "RED: the watchdog did not end the application");
            // Without the time stamp, which may hold the same digits.
            var texts = log.Split('\n').Select(line => line.Substring(line.IndexOf(' ') + 1));
            Assert.That(texts.Where(text => text.Contains("9001")), Is.Empty, "RED: a line names the injected code");
        }
    }
}
#endif
