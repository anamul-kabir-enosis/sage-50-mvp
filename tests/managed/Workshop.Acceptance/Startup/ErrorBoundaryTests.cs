using System;
using FlaUI.Core.AutomationElements;
using NUnit.Framework;

namespace Workshop.Acceptance.Startup
{
    [TestFixture]
    [Category("UI")]
    public class ErrorBoundaryTests
    {
        private static readonly TimeSpan Wait = TimeSpan.FromSeconds(10);
        private const string GenericText = "Error 9000: An unexpected error occurred.";

        private static Window MainOf(LauncherSession session)
        {
            var main = session.TryGetMainWindow(TimeSpan.FromSeconds(15));
            Assert.That(main, Is.Not.Null, "RED: the main window did not appear");
            return main;
        }

        private static void ExpectErrorBoxLoggedAndRunning(LauncherSession session, Window main, string boxText, params string[] logFragments)
        {
            var box = DiagnosticsDriver.WaitForDialog(session, main, DiagnosticsDriver.ErrorBoxCaption, Wait);
            Assert.That(box, Is.Not.Null, "RED: no native error box appeared");
            Assert.That(box.FindFirstDescendant(cf => cf.ByName(boxText)), Is.Not.Null, "RED: the error box does not show '" + boxText + "'");
            DiagnosticsDriver.DismissDialog(box);

            foreach (string fragment in logFragments)
            {
                Assert.That(session.WaitForLogContains(fragment, TimeSpan.FromSeconds(5)), Is.True,
                    "RED: the log has no '" + fragment + "':\n" + session.ReadLog());
            }
            Assert.That(session.HasExited, Is.False, "RED: the shell did not stay running");
            Assert.That(main.Properties.IsEnabled.Value, Is.True, "RED: the main window stayed disabled");
        }

        [Test]
        [Description("US3-AC1")]
        public void Boundary_InjectedNativeError_ArrivesInManagedWithCodeAndMessage()
        {
            using (var session = LauncherSession.Start("Debug", null, null))
            {
                var main = MainOf(session);
                Assert.That(DiagnosticsDriver.ChooseDiagnostics(main, "Inject native error"), Is.True, "RED: no Diagnostics > Inject native error item");

                ExpectErrorBoxLoggedAndRunning(session, main, "Error 1001: Injected native failure",
                    "managed-received code=1001 message=Injected native failure",
                    "error code=1001 message=Injected native failure");
            }
        }

        [Test]
        [Description("US3-AC2")]
        public void Boundary_HelloRaiseError2002_NativeReceivesCodeAndShellStaysRunning()
        {
            using (var session = LauncherSession.Start("Debug", null, null))
            {
                var main = MainOf(session);
                var hello = DiagnosticsDriver.OpenHello(session, main);
                Assert.That(hello, Is.Not.Null, "RED: the Hello form did not open");
                var raise = hello.FindFirstDescendant(cf => cf.ByAutomationId(DiagnosticsDriver.RaiseErrorButtonId));
                Assert.That(raise, Is.Not.Null, "RED: the Hello form has no raise-error control");

                raise.Click();

                ExpectErrorBoxLoggedAndRunning(session, main, "Error 2002: Raise error requested",
                    "native-received code=2002 message=Raise error requested",
                    "error code=2002 message=Raise error requested");
            }
        }

        [Test]
        [Description("US3-AC4")]
        public void Boundary_HelloRaiseUnexpected_GenericFailureAndShellStaysRunning()
        {
            using (var session = LauncherSession.Start("Debug", null, null))
            {
                var main = MainOf(session);
                var hello = DiagnosticsDriver.OpenHello(session, main);
                Assert.That(hello, Is.Not.Null, "RED: the Hello form did not open");
                var raise = hello.FindFirstDescendant(cf => cf.ByAutomationId(DiagnosticsDriver.RaiseUnexpectedButtonId));
                Assert.That(raise, Is.Not.Null, "RED: the Hello form has no raise-unexpected control");

                raise.Click();

                ExpectErrorBoxLoggedAndRunning(session, main, GenericText,
                    "native-received code=9000 message=An unexpected error occurred.",
                    "error code=9000 message=An unexpected error occurred.");
            }
        }

        [Test]
        [Description("US3-AC6")]
        public void Boundary_InjectedNativeException_ManagedReceivesGenericErrorAndShellStaysRunning()
        {
            using (var session = LauncherSession.Start("Debug", null, null))
            {
                var main = MainOf(session);
                Assert.That(DiagnosticsDriver.ChooseDiagnostics(main, "Inject native exception"), Is.True, "RED: no Diagnostics > Inject native exception item");

                ExpectErrorBoxLoggedAndRunning(session, main, GenericText,
                    "managed-received code=9000 message=An unexpected error occurred.",
                    "native exception: Injected native exception");
            }
        }
    }
}
