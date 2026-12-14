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

        /// <summary>Ends the scope of the test.</summary>
        [TearDown]
        public void EndCheck()
        {
            Scope.End(TestContext.CurrentContext.Result.Outcome.Status == TestStatus.Failed);
        }
    }
}
