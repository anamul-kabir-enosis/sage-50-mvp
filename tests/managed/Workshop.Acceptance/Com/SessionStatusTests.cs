using System;
using System.Linq;
using System.Threading;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using NUnit.Framework;
using Workshop.Acceptance.Startup;

namespace Workshop.Acceptance.Com
{
    [TestFixture]
    [Category("UI")]
    public class SessionStatusTests
    {
        private const string NoCompanyText = "Session status: No company";
        private const string NotRegisteredText =
            "The session-status service is not available (error 0x80040154).\n" +
            "Restart the application with the service registered.";

        private static readonly TimeSpan StartWait = TimeSpan.FromSeconds(15);
        private static readonly TimeSpan BoxWait = TimeSpan.FromSeconds(10);

        [Test]
        [Description("US1-AC1")]
        public void SessionStatus_NoCompanyOpen_ShowsNoCompany()
        {
            using (var session = LauncherSession.Start("Debug", null, null))
            {
                var main = MainOf(session);

                // SC-001: the status is shown within 2 seconds of the command.
                var box = ChooseSessionStatus(session, main, TimeSpan.FromSeconds(2));

                Assert.That(TextOf(box), Is.EqualTo(NoCompanyText), "RED: wrong session status");
                DiagnosticsDriver.DismissDialog(box);
            }
        }

        [Test]
        [Description("US1-AC2")]
        public void SessionStatus_ServiceNotRegistered_ReportsNotAvailableAndKeepsRunning()
        {
            using (var session = LauncherSession.Start("Debug", new[] { "--no-com-register" }, null))
            {
                var main = MainOf(session);

                var box = ChooseSessionStatus(session, main, BoxWait);

                Assert.That(TextOf(box), Is.EqualTo(NotRegisteredText), "RED: wrong message for an unregistered service");
                DiagnosticsDriver.DismissDialog(box);
                Assert.That(session.WaitForLogContains("com not registered: --no-com-register", TimeSpan.FromSeconds(5)), Is.True,
                    "RED: the log does not record the skipped registration:\n" + session.ReadLog());
                Assert.That(session.HasExited, Is.False, "RED: the application did not stay running");
                Assert.That(main.Properties.IsEnabled.Value, Is.True, "RED: the main window stayed disabled");
            }
        }

        [Test]
        [Description("US1-AC3")]
        public void SessionStatus_OtherInstanceExited_StillShowsNoCompany()
        {
            using (var first = LauncherSession.Start("Debug", null, null))
            using (var second = LauncherSession.Start("Debug", null, null))
            {
                MainOf(first);
                var main = MainOf(second);
                Assert.That(first.CloseMainWindow(), Is.True);
                Assert.That(first.WaitForExitCode(StartWait), Is.EqualTo(0), "the first instance did not exit cleanly");

                var box = ChooseSessionStatus(second, main, BoxWait);

                Assert.That(TextOf(box), Is.EqualTo(NoCompanyText), "RED: wrong session status in the second instance");
                DiagnosticsDriver.DismissDialog(box);
            }
        }

        private static Window MainOf(LauncherSession session)
        {
            var main = session.TryGetMainWindow(StartWait);
            Assert.That(main, Is.Not.Null, "RED: the main window did not appear");
            return main;
        }

        // Chooses Company > Session status with the mouse and returns the message box it opens.
        private static Window ChooseSessionStatus(LauncherSession session, Window main, TimeSpan boxWait)
        {
            var item = OpenCompanyItem(main, "Session status");
            Assert.That(item, Is.Not.Null, "RED: no Company > Session status item");
            Assert.That(item.IsEnabled, Is.True, "RED: Company > Session status is disabled");
            item.Click();

            var box = WaitForMessageBox(session, main, boxWait);
            Assert.That(box, Is.Not.Null, "RED: no message box within " + boxWait.TotalSeconds + " s:\n" + session.ReadLog());
            return box;
        }

        private static AutomationElement OpenCompanyItem(Window main, string caption)
        {
            var top = main.FindFirstDescendant(cf => cf.ByName("Company"));
            if (top == null)
            {
                return null;
            }
            for (int attempt = 0; attempt < 3; attempt++)
            {
                main.SetForeground();
                Thread.Sleep(300);
                top.Click();
                var deadline = DateTime.UtcNow + TimeSpan.FromSeconds(2);
                do
                {
                    var item = main.Automation.GetDesktop().FindFirstDescendant(
                        cf => cf.ByName(caption).And(cf.ByControlType(ControlType.MenuItem)));
                    if (item != null)
                    {
                        return item;
                    }
                    Thread.Sleep(100);
                } while (DateTime.UtcNow < deadline);
            }
            return null;
        }

        private static Window WaitForMessageBox(LauncherSession session, Window main, TimeSpan timeout)
        {
            var deadline = DateTime.UtcNow + timeout;
            while (DateTime.UtcNow < deadline && !session.HasExited)
            {
                try
                {
                    var box = DiagnosticsDriver.TopLevelWindows(session, main)
                        .FirstOrDefault(w => w.Properties.ClassName.ValueOrDefault == "#32770");
                    if (box != null)
                    {
                        return box.AsWindow();
                    }
                }
                catch (Exception)
                {
                    // the window tree is changing; retry until the deadline
                }
                Thread.Sleep(50);
            }
            return null;
        }

        private static string TextOf(Window box)
        {
            var parts = box.FindAllDescendants(cf => cf.ByControlType(ControlType.Text))
                .Select(t => t.Properties.Name.ValueOrDefault);
            return string.Join("\n", parts).Replace("\r\n", "\n");
        }
    }
}
