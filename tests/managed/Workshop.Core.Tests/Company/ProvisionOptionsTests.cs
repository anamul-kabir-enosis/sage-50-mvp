using System;
using NUnit.Framework;
using Workshop.Core.Company;

namespace Workshop.Core.Tests.Company
{
    [TestFixture]
    [Category("Unit")]
    public class ProvisionOptionsTests
    {
        [Test]
        [Description("A-1: step timeout default is 30 seconds")]
        public void StepTimeout_Default_IsThirtySeconds()
        {
            var options = new ProvisionOptions();

            Assert.That(options.StepTimeout, Is.EqualTo(TimeSpan.FromSeconds(30)), "RED: default step timeout is not 30 seconds");
        }
    }
}
