#if WSA_TEST_HOOKS
using System;
using System.Diagnostics;
using NUnit.Framework;
using Workshop.Contracts.Interop;
using FaultPoints = Workshop.Contracts.Testing.FaultPoints;

namespace Workshop.Core.Tests.Testing
{
    /// <summary>The managed fault hook, driven through the WSA_FAULTS of the test process.</summary>
    [TestFixture]
    [Category("Unit")]
    public class FaultPointsTests
    {
        private static readonly string[] PointNames =
        {
            "provision.after_create_db",
            "provision.before_ready",
            "posting.after_stock_write",
            "posting.before_commit",
            "item.before_commit",
            "open.after_native_connect",
            "open.after_managed_connect",
            "close.during_critical_write",
            "diag.selftest",
        };

        private string _previous;

        [SetUp]
        public void KeepSetting()
        {
            _previous = Environment.GetEnvironmentVariable("WSA_FAULTS");
        }

        [TearDown]
        public void RestoreSetting()
        {
            Environment.SetEnvironmentVariable("WSA_FAULTS", _previous);
        }

        [Test]
        [Description("US2-AC4")]
        public void Reach_BlockNeverSignalled_ThrowsInjectedCodeAfterTimeout()
        {
            Set("diag.selftest:block:wsa07_never");

            var watch = Stopwatch.StartNew();
            var failure = Catch(() => FaultPoints.Reach("diag.selftest"));
            watch.Stop();

            Assert.That(failure, Is.Not.Null, "RED: a block that is never signalled did not fail");
            Assert.That(failure.Code, Is.EqualTo(9001), "RED: not the injected code");
            Assert.That(watch.ElapsedMilliseconds, Is.InRange(29950, 35000), "RED: the block did not end after 30 s");
        }

        [Test]
        [Description("US2-AC5")]
        public void Reach_UnknownOrMalformedSetting_DoesNothing()
        {
            Set("no.such.point:fail,diag.selftest,diag.selftest:explode,diag.selftest:delay:abc,diag.selftest:block:");

            Assert.That(() => FaultPoints.Reach("diag.selftest"), Throws.Nothing, "an ignored entry changed the point");
            Assert.That(() => FaultPoints.Reach("no.such.point"), Throws.Nothing, "an unknown point reported a fault");
        }

        [Test]
        [Description("US2-AC9")]
        public void Reach_AllNamesSetToFail_ThrowsInjectedCodeForEach()
        {
            Set(string.Join(",", Array.ConvertAll(PointNames, name => name + ":fail")));

            foreach (string name in PointNames)
            {
                var failure = Catch(() => FaultPoints.Reach(name));
                Assert.That(failure, Is.Not.Null, "RED: no failure at " + name);
                Assert.That(failure.Code, Is.EqualTo(9001), "RED: not the injected code at " + name);
            }

            Assert.That(FaultPoints.Names, Is.EquivalentTo(PointNames), "RED: the known names differ");
            Assert.That(new[] { 0, 1001, 2002, 4001, 9000 }, Does.Not.Contain(FaultPoints.InjectedFaultCode),
                "the injected code is already in use");

            Set(" diag.selftest:fail ,diag.selftest:explode,diag.selftest:delay:abc,diag.selftest");
            Assert.That(Catch(() => FaultPoints.Reach("diag.selftest")), Is.Not.Null,
                "RED: an ignored later entry replaced a valid one");

            Set("diag.selftest:fail,diag.selftest:delay:0");
            Assert.That(() => FaultPoints.Reach("diag.selftest"), Throws.Nothing, "the last valid entry did not win");
        }

        private static void Set(string faults)
        {
            Environment.SetEnvironmentVariable("WSA_FAULTS", faults);
        }

        private static InteropException Catch(Action reach)
        {
            try
            {
                reach();
                return null;
            }
            catch (InteropException e)
            {
                return e;
            }
        }
    }
}
#endif
