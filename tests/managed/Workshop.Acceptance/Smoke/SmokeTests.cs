#if DEBUG
using NUnit.Framework;
using Workshop.Acceptance.Harness;

namespace Workshop.Acceptance.Smoke
{
    /// <summary>Starts the real application, opens the Hello diagnostic and closes the application.</summary>
    [TestFixture]
    [Category("Smoke")]
    public class SmokeTests : AcceptanceCheck
    {
        /// <summary>The application is driven through its windows and ends with exit code 0.</summary>
        [Test]
        [Description("US1-AC1")]
        public void Smoke_OpenHelloAndClose_ApplicationExitsWithCodeZero()
        {
            var application = Scope.Launch();
            Assert.That(application.ProcessId, Is.GreaterThan(0), "RED: the application was not started");

            var main = application.WaitForMainWindow();
            Assert.That(main.Title, Is.EqualTo("Workshop Accounting — No company"), "RED: wrong main window title");

            var hello = main.OpenHello();
            Assert.That(hello.Button(HelloFormPage.CloseButtonId), Is.Not.Null, "RED: the Hello diagnostic did not open");

            application.RequestClose();
            Assert.That(application.WaitForExit(), Is.EqualTo(0), "RED: exit code is not 0");
        }
    }
}
#endif
