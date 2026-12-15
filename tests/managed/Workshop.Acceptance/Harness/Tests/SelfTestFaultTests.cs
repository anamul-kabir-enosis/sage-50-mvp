#if DEBUG && WSA_TEST_HOOKS
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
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

        private sealed class FaultLine
        {
            internal DateTime Time;
            internal string Text;
        }

        // The lines of one side of the point; a log line is "<UTC time> <LEVEL> <text>".
        private static List<FaultLine> FaultLines(string log, string side)
        {
            var found = new List<FaultLine>();
            foreach (string line in log.Split('\n'))
            {
                string trimmed = line.TrimEnd('\r');
                if (trimmed.Length < 26 || !trimmed.Contains("fault diag.selftest side=" + side))
                {
                    continue;
                }

                found.Add(new FaultLine
                {
                    Time = DateTime.ParseExact(
                        trimmed.Substring(0, 24), "yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture,
                        DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal),
                    Text = trimmed.Substring(trimmed.IndexOf(' ', 25) + 1),
                });
            }

            return found;
        }

        private static bool Has(List<FaultLine> lines, string ending)
        {
            return lines.Any(line => line.Text.EndsWith(ending, StringComparison.Ordinal));
        }

        /// <summary>A forced failure is logged by the native side and by the managed side.</summary>
        [Test]
        [Description("US2-AC1")]
        public void SelfTest_FaultSetToFail_ExitsTwelveAndLogsBothSides()
        {
            var application = StartSelfTest("diag.selftest:fail");

            Assert.That(application.WaitForExit(), Is.EqualTo(12), "the self-test did not end with 12");

            string log = application.ReadLog();
            foreach (string side in new[] { "native", "managed" })
            {
                Assert.That(Has(FaultLines(log, side), "code=9001"), Is.True, "RED: no " + side + " line names diag.selftest with 9001");
            }
        }

        /// <summary>A delay holds each side at the point for the set time, then the self-test passes.</summary>
        [Test]
        [Description("US2-AC2")]
        public void SelfTest_FaultSetToDelay_HoldsEachSideThenPasses()
        {
            var application = StartSelfTest("diag.selftest:delay:1000");

            Assert.That(application.WaitForExit(), Is.EqualTo(0), "the self-test did not pass");

            string log = application.ReadLog();
            foreach (string side in new[] { "native", "managed" })
            {
                var lines = FaultLines(log, side);
                var reached = lines.FirstOrDefault(line => line.Text.EndsWith(" reached", StringComparison.Ordinal));
                var left = lines.FirstOrDefault(line => line.Text.EndsWith(" left", StringComparison.Ordinal));
                Assert.That(reached, Is.Not.Null, "RED: no " + side + " reached line");
                Assert.That(left, Is.Not.Null, "RED: no " + side + " left line");
                // 50 ms of timer tolerance, as in the scenario.
                Assert.That(
                    (left.Time - reached.Time).TotalMilliseconds, Is.GreaterThanOrEqualTo(950), "the " + side + " side was not held for 1000 ms");
            }
        }

        /// <summary>A blocked point leaves only after the test signals the named event.</summary>
        [Test]
        [Description("US2-AC3")]
        public void SelfTest_BlockedPointReleased_LeavesAfterSignalAndPasses()
        {
            using (var release = new EventWaitHandle(false, EventResetMode.ManualReset, "wsa07_release"))
            {
                var application = StartSelfTest("diag.selftest:block:wsa07_release");

                bool reached = false;
                DateTime timeout = DateTime.UtcNow.AddSeconds(10);
                while (!reached && DateTime.UtcNow < timeout)
                {
                    reached = Has(FaultLines(application.ReadLog(), "native"), " reached");
                    if (!reached)
                    {
                        Thread.Sleep(50);
                    }
                }

                Assert.That(reached, Is.True, "the native side did not reach the point");

                // Half a second later, and still inside the 4000 ms watchdog of the self-test.
                Thread.Sleep(500);
                Assert.That(
                    Has(FaultLines(application.ReadLog(), "native"), " left"), Is.False, "the native side left the point before the signal");

                DateTime signalled = DateTime.UtcNow;
                release.Set();

                Assert.That(application.WaitForExit(), Is.EqualTo(0), "the self-test did not pass");

                string log = application.ReadLog();
                foreach (string side in new[] { "native", "managed" })
                {
                    var left = FaultLines(log, side).FirstOrDefault(line => line.Text.EndsWith(" left", StringComparison.Ordinal));
                    Assert.That(left, Is.Not.Null, "RED: no " + side + " left line");
                    // The log time is cut to milliseconds.
                    Assert.That(left.Time, Is.GreaterThanOrEqualTo(signalled.AddMilliseconds(-2)), "the " + side + " side left before the signal");
                }
            }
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
