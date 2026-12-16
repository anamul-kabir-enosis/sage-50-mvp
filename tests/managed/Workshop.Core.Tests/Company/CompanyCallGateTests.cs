using NUnit.Framework;
using Workshop.Core.Company;
using Workshop.Core.Tests.Company.Fakes;

namespace Workshop.Core.Tests.Company
{
    [TestFixture]
    [Category("Unit")]
    public class CompanyCallGateTests
    {
        [Test]
        [Description("US4-AC8")]
        public void ListReady_WithoutSessionToken_RefusesBeforeRead()
        {
            var gate = new CompanyCallGate(new FakeSessionTokenValidator("token-valid"));
            int reads = 0;

            Assert.Throws<SessionTokenRefusedException>(() => gate.Run<int>(null, () => { reads++; return 1; }));

            Assert.That(reads, Is.EqualTo(0), "RED: the read ran without a session token");
        }

        [Test]
        [Description("US4-AC9")]
        public void Find_InvalidSessionToken_RefusesBeforeRead()
        {
            var gate = new CompanyCallGate(new FakeSessionTokenValidator("token-valid"));
            int reads = 0;

            Assert.Throws<SessionTokenRefusedException>(() => gate.Run<int>("token-wrong", () => { reads++; return 1; }));

            Assert.That(reads, Is.EqualTo(0), "RED: the read ran with an invalid session token");
        }

        [Test]
        [Description("FR-015, FR-016: a valid token invokes the operation once")]
        public void Run_ValidToken_InvokesOperationOnce()
        {
            var gate = new CompanyCallGate(new FakeSessionTokenValidator("token-valid"));
            int calls = 0;

            int result = gate.Run("token-valid", () => { calls++; return 42; });

            Assert.That(calls, Is.EqualTo(1), "RED: operation not invoked exactly once");
            Assert.That(result, Is.EqualTo(42));
        }
    }
}
