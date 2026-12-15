#if WSA_TEST_HOOKS
using NUnit.Framework;
using Workshop.Contracts.Interop;

namespace Workshop.Core.Tests.Interop
{
    [TestFixture]
    [Category("Unit")]
    public class FaultPointsTests
    {
        [Test]
        [Description("US1-AC4, US1-AC7, US1-AC10")]
        public void Parse_WsaFaultsList_ReturnsNamedPointsAndActions()
        {
            FaultPoints faults = FaultPoints.Parse(
                "launcher.unhandled_error:throw,launcher.log_folder_unavailable:fail, shell.start_failure:fail,bogus.point:fail,malformed");

            Assert.That(faults, Is.Not.Null, "RED: no FaultPoints returned");
            Assert.That(faults.Has("launcher.unhandled_error"), Is.True, "RED: launcher.unhandled_error missing");
            Assert.That(faults.GetAction("launcher.unhandled_error"), Is.EqualTo("throw"));
            Assert.That(faults.Has("launcher.log_folder_unavailable"), Is.True, "RED: launcher.log_folder_unavailable missing");
            Assert.That(faults.Has("shell.start_failure"), Is.True, "RED: shell.start_failure missing");
            Assert.That(faults.GetAction("shell.start_failure"), Is.EqualTo("fail"));
            Assert.That(faults.Has("view.hello_open_failure"), Is.False);
            Assert.That(faults.Has("bogus.point"), Is.False, "RED: unknown name must be ignored");
        }

        [Test]
        [Description("US1-AC4")]
        public void Parse_NullOrEmpty_HasNoPoints()
        {
            Assert.That(FaultPoints.Parse(null).Has("launcher.unhandled_error"), Is.False, "RED: null input");
            Assert.That(FaultPoints.Parse("").Has("launcher.unhandled_error"), Is.False, "RED: empty input");
        }
    }
}
#endif
