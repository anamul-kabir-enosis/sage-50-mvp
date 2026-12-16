using NUnit.Framework;
using Workshop.Core.Company;

namespace Workshop.Core.Tests.Company
{
    [TestFixture]
    [Category("Unit")]
    public class DatabaseStateDecisionTests
    {
        [Test]
        [Description("FR-019: a database that still exists after a failed removal is a leftover")]
        public void Decide_ExistsAfterFailedRemoval_IsLeftover()
        {
            Assert.That(DatabaseStateDecision.Decide(DatabaseState.Exists), Is.EqualTo(CleanupOutcome.Leftover), "RED: exists is a leftover");
        }

        [Test]
        [Description("FR-019: an unknown state is a possible leftover")]
        public void Decide_UnknownState_IsPossibleLeftover()
        {
            Assert.That(DatabaseStateDecision.Decide(DatabaseState.Unknown), Is.EqualTo(CleanupOutcome.PossibleLeftover), "RED: unknown is a possible leftover");
        }

        [Test]
        [Description("FR-011: only a verified absent database clears the creator pointer")]
        public void Decide_VerifiedAbsent_IsCleared()
        {
            Assert.That(DatabaseStateDecision.Decide(DatabaseState.Absent), Is.EqualTo(CleanupOutcome.Cleared), "RED: absent clears the pointer");
        }
    }
}
