using System;
using System.Collections.Generic;
using System.Linq;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Input;
using FlaUI.Core.WindowsAPI;
using NUnit.Framework;

namespace Workshop.Acceptance.Startup
{
    [TestFixture]
    [Category("UI")]
    public class DiagnosticsHelloTests
    {
        private static readonly TimeSpan Wait = TimeSpan.FromSeconds(10);

        private static Window MainOf(LauncherSession session)
        {
            var main = session.TryGetMainWindow(TimeSpan.FromSeconds(15));
            Assert.That(main, Is.Not.Null, "RED: the main window did not appear");
            return main;
        }

        private static Window HelloOf(LauncherSession session, Window main)
        {
            var hello = DiagnosticsDriver.OpenHello(session, main);
            Assert.That(hello, Is.Not.Null, "RED: choosing Diagnostics > Hello did not open the Hello form");
            return hello;
        }

        private static string FocusedId(Window window)
        {
            return window.Automation.FocusedElement()?.Properties.AutomationId.ValueOrDefault;
        }

        [Test]
        [Description("US2-AC1")]
        public void Hello_ChooseDiagnosticsHello_OpensModelessOwnedByMainFrame()
        {
            using (var session = LauncherSession.Start("Debug", null, null))
            {
                var main = MainOf(session);
                var hello = HelloOf(session, main);

                Assert.That(hello.Title, Is.EqualTo("Hello"), "RED: wrong form title");
                Assert.That(DiagnosticsDriver.OwnerOf(hello), Is.EqualTo(main.Properties.NativeWindowHandle.Value),
                    "RED: the Hello form is not owned by the main frame");
                Assert.That(main.Properties.IsEnabled.Value, Is.True, "RED: the Hello form is modal (main window disabled)");
                foreach (string id in new[]
                {
                    DiagnosticsDriver.NativeCallbackButtonId, DiagnosticsDriver.CloseButtonId,
                })
                {
                    Assert.That(hello.FindFirstDescendant(cf => cf.ByAutomationId(id)), Is.Not.Null, "RED: no control " + id);
                }
            }
        }

        [Test]
        [Description("US2-AC2")]
        public void Hello_PressTab_MovesFocusToNextControl()
        {
            using (var session = LauncherSession.Start("Debug", null, null))
            {
                var main = MainOf(session);
                var hello = HelloOf(session, main);
                hello.SetForeground();
                hello.FindFirstDescendant(cf => cf.ByAutomationId(DiagnosticsDriver.NativeCallbackButtonId)).Focus();
                Assert.That(FocusedId(hello), Is.EqualTo(DiagnosticsDriver.NativeCallbackButtonId), "RED: first control not focused");

                Keyboard.Type(VirtualKeyShort.TAB);
                System.Threading.Thread.Sleep(300);

                string expected = hello.FindFirstDescendant(cf => cf.ByAutomationId(DiagnosticsDriver.RaiseErrorButtonId)) != null
                    ? DiagnosticsDriver.RaiseErrorButtonId
                    : DiagnosticsDriver.CloseButtonId;
                Assert.That(FocusedId(hello), Is.EqualTo(expected), "RED: Tab did not move focus to the next control");
            }
        }

        [Test]
        [Description("US2-AC8")]
        public void Hello_PressEnter_ActivatesDefaultControl()
        {
            using (var session = LauncherSession.Start("Debug", null, null))
            {
                var main = MainOf(session);
                var hello = HelloOf(session, main);
                hello.SetForeground();
                hello.FindFirstDescendant(cf => cf.ByAutomationId(DiagnosticsDriver.NativeCallbackButtonId)).Focus();

                Keyboard.Type(VirtualKeyShort.ENTER);

                var box = DiagnosticsDriver.WaitForDialog(session, main, DiagnosticsDriver.InfoBoxCaption, Wait);
                Assert.That(box, Is.Not.Null, "RED: Enter did not activate the default (native-callback) control");
                DiagnosticsDriver.DismissDialog(box);
            }
        }

        [Test]
        [Description("US2-AC9")]
        public void Hello_PressEsc_ClosesFormAndMainWindowStays()
        {
            using (var session = LauncherSession.Start("Debug", null, null))
            {
                var main = MainOf(session);
                var hello = HelloOf(session, main);
                hello.SetForeground();

                Keyboard.Type(VirtualKeyShort.ESCAPE);

                Assert.That(DiagnosticsDriver.WaitForNoHelloForm(session, main, Wait), Is.True, "RED: Esc did not close the Hello form");
                Assert.That(session.HasExited, Is.False, "RED: the main window went away with the form");
                Assert.That(main.Title, Is.EqualTo(StartupShellTests.NoCompanyTitle));
            }
        }

        [Test]
        [Description("US2-AC3")]
        public void Hello_NativeCallbackControl_ShowsMainFrameOwnedMessageBox()
        {
            using (var session = LauncherSession.Start("Debug", null, null))
            {
                var main = MainOf(session);
                var hello = HelloOf(session, main);

                hello.FindFirstDescendant(cf => cf.ByAutomationId(DiagnosticsDriver.NativeCallbackButtonId)).Click();

                var box = DiagnosticsDriver.WaitForDialog(session, main, DiagnosticsDriver.InfoBoxCaption, Wait);
                Assert.That(box, Is.Not.Null, "RED: no native information box appeared");
                Assert.That(DiagnosticsDriver.OwnerOf(box), Is.EqualTo(main.Properties.NativeWindowHandle.Value),
                    "RED: the message box is not owned by the main frame");
                var text = box.FindFirstDescendant(cf => cf.ByName("Native callback received from the Hello form."));
                Assert.That(text, Is.Not.Null, "RED: the box does not show the callback text");
                DiagnosticsDriver.DismissDialog(box);
            }
        }

        [Test]
        [Description("US2-AC4")]
        public void Shell_CloseMainWindowWithHelloOpen_ClosesFormAndExitsZero()
        {
            using (var session = LauncherSession.Start("Debug", null, null))
            {
                var main = MainOf(session);
                HelloOf(session, main);

                Assert.That(session.CloseMainWindow(), Is.True);

                Assert.That(session.WaitForExitCode(TimeSpan.FromSeconds(15)), Is.EqualTo(0), "RED: exit code is not 0");
            }
        }

        [Test]
        [Description("US2-AC7")]
        public void Hello_ChooseAgain_BringsExistingFormForward()
        {
            using (var session = LauncherSession.Start("Debug", null, null))
            {
                var main = MainOf(session);
                var hello = HelloOf(session, main);
                System.Threading.Thread.Sleep(1000);
                var helloHandle = DiagnosticsDriver.WaitForHelloForm(session, main, TimeSpan.FromSeconds(5)).Properties.NativeWindowHandle.Value;
                main.SetForeground();
                System.Threading.Thread.Sleep(300);

                DiagnosticsDriver.PostCommand(main, 150);
                System.Threading.Thread.Sleep(1500);

                Assert.That(DiagnosticsDriver.CountHelloForms(session, main), Is.EqualTo(1), "RED: a second Hello form was opened");
                var deadline = DateTime.UtcNow + TimeSpan.FromSeconds(4);
                while (DiagnosticsDriver.ForegroundHandle() != helloHandle && DateTime.UtcNow < deadline)
                {
                    System.Threading.Thread.Sleep(100);
                }
                Assert.That(DiagnosticsDriver.ForegroundHandle(), Is.EqualTo(helloHandle),
                    "RED: the existing Hello form was not brought to the front; foreground is '" + DiagnosticsDriver.ForegroundTitle() + "' " + DiagnosticsDriver.ForegroundHandle() + " vs " + helloHandle + ", forms: " + string.Join(",", DiagnosticsDriver.TopLevelWindows(session, main).Select(w => w.Properties.NativeWindowHandle.ValueOrDefault + ":" + w.Properties.Name.ValueOrDefault)));
            }
        }

        [Test]
        [Description("US2-AC10")]
        public void Hello_OpenFailureFault_ShowsErrorBoxLogsAndMainWindowStays()
        {
            var faults = new Dictionary<string, string> { { "WSA_FAULTS", "view.hello_open_failure:throw" } };
            using (var session = LauncherSession.Start("Debug", null, faults))
            {
                var main = MainOf(session);
                Assert.That(DiagnosticsDriver.ChooseDiagnostics(main, "Hello"), Is.True, "RED: no Diagnostics > Hello menu item");

                var box = DiagnosticsDriver.WaitForDialog(session, main, DiagnosticsDriver.ErrorBoxCaption, Wait);
                Assert.That(box, Is.Not.Null, "RED: no native error box appeared");
                Assert.That(box.FindFirstDescendant(cf => cf.ByName("Error 4001: The Hello view could not be opened.")), Is.Not.Null,
                    "RED: the error box does not show code 4001 and its message");
                DiagnosticsDriver.DismissDialog(box);

                Assert.That(session.WaitForLogContains("4001", TimeSpan.FromSeconds(5)), Is.True, "RED: error 4001 not logged");
                Assert.That(DiagnosticsDriver.CountHelloForms(session, main), Is.EqualTo(0), "RED: a Hello form exists after the failure");
                Assert.That(session.HasExited, Is.False, "RED: the main window did not stay");
            }
        }

        [Test]
        [Description("US2-AC11")]
        public void Hello_ReopenAfterEscClose_OpensNewForm()
        {
            using (var session = LauncherSession.Start("Debug", null, null))
            {
                var main = MainOf(session);
                var first = HelloOf(session, main);
                var firstHandle = first.Properties.NativeWindowHandle.Value;
                first.SetForeground();
                Keyboard.Type(VirtualKeyShort.ESCAPE);
                Assert.That(DiagnosticsDriver.WaitForNoHelloForm(session, main, Wait), Is.True, "RED: Esc did not close the Hello form");

                var second = HelloOf(session, main);

                Assert.That(second.Properties.NativeWindowHandle.Value, Is.Not.EqualTo(firstHandle), "RED: the closed form was reused");
                Assert.That(DiagnosticsDriver.CountHelloForms(session, main), Is.EqualTo(1));
            }
        }
    }
}
