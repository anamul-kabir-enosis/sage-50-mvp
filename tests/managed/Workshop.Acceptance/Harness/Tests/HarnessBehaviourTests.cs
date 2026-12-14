#if DEBUG
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;

namespace Workshop.Acceptance.Harness.Tests
{
    /// <summary>What the harness reports and keeps while it drives the real application (needs the Debug Diagnostics menu).</summary>
    [TestFixture]
    [Category("UI")]
    public class HarnessBehaviourTests : AcceptanceCheck
    {
        private const string ApplicationName = "Workshop Accounting";
        private const string NoCompanyTitle = "Workshop Accounting — No company";

        private static IDictionary<string, string> Faults(string value)
        {
            return new Dictionary<string, string> { { "WSA_FAULTS", value } };
        }

        private AppSession Start(IDictionary<string, string> environment = null)
        {
            var application = Scope.Launch(environment: environment);
            Assert.That(application.ProcessId, Is.GreaterThan(0), "RED: the application was not started");
            return application;
        }

        private static void AssertEvidence(CheckReport report, AppSession application, string logText)
        {
            Assert.That(report.Failed, Is.True, "RED: the check is not reported as failed");
            Assert.That(report.EvidenceFolder, Does.Contain("TestResults"), "RED: no evidence folder under TestResults");
            Assert.That(Path.Combine(report.EvidenceFolder, "screenshot.png"), Does.Exist, "RED: no screenshot");
            string log = Path.Combine(report.EvidenceFolder, "instance-" + application.ProcessId + ".log");
            Assert.That(log, Does.Exist, "RED: no log of the instance");
            Assert.That(File.ReadAllText(log), Does.Contain(logText), "RED: the kept log does not show the failure");
        }

        /// <summary>The main window reports its title and the session state of status bar pane 0.</summary>
        [Test]
        [Description("US1-AC2")]
        public void MainWindow_NoCompanyOpen_ReportsTitleAndSessionState()
        {
            var main = Start().WaitForMainWindow();

            Assert.That(main.Title, Is.EqualTo(NoCompanyTitle), "RED: wrong main window title");
            Assert.That(main.SessionState, Is.EqualTo("No company"), "RED: wrong session state");
        }

        /// <summary>A WinForms control is found by its Name, the native confirmation by its title and button.</summary>
        [Test]
        [Description("US1-AC3")]
        public void HelloDiagnostic_NativeCallbackTriggered_ConfirmationIsFoundAndAcknowledged()
        {
            var main = Start().WaitForMainWindow();
            var hello = main.OpenHello();
            Assert.That(hello.Button(HelloFormPage.NativeCallbackButtonId), Is.Not.Null, "RED: no native-callback button");

            hello.Press(HelloFormPage.NativeCallbackButtonId);
            var confirmation = main.WaitForNativeDialog(ApplicationName);
            var ok = confirmation.Button("OK");
            Assert.That(ok, Is.Not.Null, "RED: the confirmation has no OK button");
            ok.Invoke();

            Assert.That(() => confirmation.WaitForClosed(), Throws.Nothing, "RED: the confirmation was not acknowledged");
        }

        /// <summary>A failed check keeps a screenshot and the log of its instance.</summary>
        [Test]
        [Description("US1-AC4")]
        public void FailedCheck_HelloDoesNotOpen_KeepsScreenshotAndLog()
        {
            var application = Start(Faults("view.hello_open_failure:throw"));
            var main = application.WaitForMainWindow();
            Assert.That(() => main.OpenHello(), Throws.TypeOf<HarnessException>(), "RED: opening the Hello diagnostic did not fail");

            var report = Scope.End(true);

            AssertEvidence(report, application, "open view failed: InteropException");
            Assert.That(application.HasExited, Is.True, "RED: the instance of the failed check is still running");
        }

        /// <summary>An instance that does not close is ended, and only the instance the check started.</summary>
        [Test]
        [Description("US1-AC5")]
        public void CheckEnd_InstanceDoesNotClose_EndsOnlyItsOwnInstanceAndFails()
        {
            var application = Start();
            application.WaitForMainWindow();
            var otherScope = new CheckScope(TestContext.CurrentContext.Test.Name + "_other");
            try
            {
                var other = otherScope.Launch();
                Assert.That(other.ProcessId, Is.GreaterThan(0), "RED: the other application was not started");
                other.WaitForMainWindow();
                NativeMethods.SuspendProcess(application.ProcessId);

                var report = Scope.End(false);

                Assert.That(report.Failed, Is.True, "RED: the check is not reported as failed");
                Assert.That(report.Reasons, Is.Not.Empty, "RED: no reason is reported");
                Assert.That(application.HasExited, Is.True, "RED: the instance of the check is still running");
                Assert.That(other.HasExited, Is.False, "RED: the instance the check did not start was ended");
            }
            finally
            {
                otherScope.End(false);
            }
        }

        /// <summary>An application that shows no main window fails the check, which keeps its evidence.</summary>
        [Test]
        [Description("US1-AC6")]
        public void MainWindowWait_NoWindowAppears_FailsCheckWithEvidence()
        {
            var application = Start(Faults("shell.start_failure:fail"));
            Assert.That(() => application.WaitForMainWindow(), Throws.TypeOf<HarnessException>(),
                "RED: waiting for the main window did not fail");

            var report = Scope.End(true);

            AssertEvidence(report, application, "shell.start_failure");
        }
    }
}
#endif
