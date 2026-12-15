using NUnit.Framework;

namespace Workshop.Acceptance.Harness.Tests
{
    /// <summary>One check drives two instances of the application separately.</summary>
    [TestFixture]
    [Category("UI")]
    public class TwoInstancesTests : AcceptanceCheck
    {
        /// <summary>Closing the first instance leaves the second one running and responding.</summary>
        [Test]
        [Description("US4-AC1")]
        public void TwoInstances_FirstClosed_SecondKeepsRunning()
        {
            var first = Scope.Launch();
            AppSession second = null;
            Assert.That(() => { second = Scope.Launch(); }, Throws.Nothing, "RED: one scope refuses the second launch");
            first.WaitForMainWindow();
            var secondWindow = second.WaitForMainWindow();
            Assert.That(second.ProcessId, Is.Not.EqualTo(first.ProcessId), "both launches gave the same instance");

            first.RequestClose();

            Assert.That(first.WaitForExit(), Is.EqualTo(0), "the first instance did not exit with code 0");
            Assert.That(second.HasExited, Is.False, "the second instance ended with the first");
            Assert.That(secondWindow.SessionState, Is.EqualTo("No company"), "the second instance does not report its state");
        }
    }
}
