using System;
using NUnit.Framework;
using NUnit.Framework.Interfaces;

namespace Workshop.Acceptance.Harness
{
    /// <summary>Base fixture of a check: makes a scope before each test and ends it afterwards.</summary>
    public abstract class AcceptanceCheck
    {
        /// <summary>The scope of the running test.</summary>
        protected CheckScope Scope { get; private set; }

        /// <summary>Creates the scope of the test.</summary>
        [SetUp]
        public void BeginCheck()
        {
            Scope = new CheckScope(TestContext.CurrentContext.Test.Name);
        }

        /// <summary>Ends the scope of the test; a test that passed fails here when its instance did not close.</summary>
        [TearDown]
        public void EndCheck()
        {
            // A test that ended its scope itself has read the report already.
            if (Scope.Ended)
            {
                return;
            }

            bool testFailed = TestContext.CurrentContext.Result.Outcome.Status == TestStatus.Failed;
            var report = Scope.End(testFailed);
            if (report.EvidenceFolder != null)
            {
                TestContext.Progress.WriteLine("Evidence: " + report.EvidenceFolder);
            }

            if (!testFailed && report.Failed)
            {
                Assert.Fail(string.Join(Environment.NewLine, report.Reasons));
            }
        }
    }
}
