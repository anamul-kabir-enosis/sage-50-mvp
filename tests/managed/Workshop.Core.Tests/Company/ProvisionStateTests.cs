using NUnit.Framework;
using Workshop.Core.Company;

namespace Workshop.Core.Tests.Company
{
    [TestFixture]
    [Category("Unit")]
    public class ProvisionStateTests
    {
        [Test]
        [Description("Definitions: row state transitions")]
        public void Transition_ReservedToProvisioning_IsAllowed()
        {
            Assert.That(ProvisionStateRules.CanTransition(ProvisionState.Reserved, ProvisionState.Provisioning, creatorPointerSet: true), Is.True);
        }

        [Test]
        [Description("Definitions: row state transitions")]
        public void Transition_ProvisioningToReady_IsAllowed()
        {
            Assert.That(ProvisionStateRules.CanTransition(ProvisionState.Provisioning, ProvisionState.Ready, creatorPointerSet: true), Is.True);
        }

        [Test]
        [Description("Definitions: reserved or provisioning, failure, mark failed")]
        public void Transition_ReservedOrProvisioningToFailed_IsAllowed()
        {
            Assert.That(ProvisionStateRules.CanTransition(ProvisionState.Reserved, ProvisionState.Failed, creatorPointerSet: true), Is.True);
            Assert.That(ProvisionStateRules.CanTransition(ProvisionState.Provisioning, ProvisionState.Failed, creatorPointerSet: false), Is.True);
        }

        [Test]
        [Description("Definitions: failed, creator pointer cleared, takeover")]
        public void Transition_FailedToReserved_WithPointerCleared_IsAllowed()
        {
            Assert.That(ProvisionStateRules.CanTransition(ProvisionState.Failed, ProvisionState.Reserved, creatorPointerSet: false), Is.True);
        }

        [Test]
        [Description("Definitions: failed, creator pointer set, retry refused until cleared")]
        public void Transition_FailedToReserved_WithPointerSet_IsRejected()
        {
            Assert.That(ProvisionStateRules.CanTransition(ProvisionState.Failed, ProvisionState.Reserved, creatorPointerSet: true), Is.False);
        }

        [Test]
        [Description("Definitions: reserved cannot skip provisioning")]
        public void Transition_ReservedToReady_IsRejected()
        {
            Assert.That(ProvisionStateRules.CanTransition(ProvisionState.Reserved, ProvisionState.Ready, creatorPointerSet: true), Is.False);
        }

        [TestCase(ProvisionState.Ready, ProvisionState.Failed)]
        [TestCase(ProvisionState.Ready, ProvisionState.Reserved)]
        [TestCase(ProvisionState.Ready, ProvisionState.Provisioning)]
        [TestCase(ProvisionState.Failed, ProvisionState.Ready)]
        [TestCase(ProvisionState.Failed, ProvisionState.Provisioning)]
        [TestCase(ProvisionState.Provisioning, ProvisionState.Reserved)]
        [Description("Definitions: no other transition exists")]
        public void Transition_NotInTable_IsRejected(ProvisionState from, ProvisionState to)
        {
            Assert.That(ProvisionStateRules.CanTransition(from, to, creatorPointerSet: false), Is.False);
        }
    }
}
