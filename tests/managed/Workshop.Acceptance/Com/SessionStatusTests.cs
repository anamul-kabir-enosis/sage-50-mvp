using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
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
        internal const string RevokedLine = "com exit instances=0 revoked=true";

        internal const int SessionStatusCommandId = 114;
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
                Assert.That(session.WaitForLogContains("com activation failed hr=0x80040154", TimeSpan.FromSeconds(5)), Is.True,
                    "RED: the log does not record the failed activation:\n" + session.ReadLog());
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

        [Test]
        [Description("US3-AC1")]
        public void Exit_AfterTenStatusChecks_LogsRevokedWithNoInstances()
        {
            using (var session = LauncherSession.Start("Debug", null, null))
            {
                var main = MainOf(session);

                // SC-002: ten checks leave no live instance behind.
                for (int check = 0; check < 10; check++)
                {
                    CheckStatus(session, main);
                }
                var log = CloseAndReadLog(session);

                Assert.That(log, Does.Contain(RevokedLine), "RED: no revocation with zero instances in the log:\n" + log);
            }
        }

        [Test]
        [Description("US3-AC2")]
        public void ComSelfTest_AfterRevocation_ActivationReportsClassNotRegistered()
        {
            var log = RunSelfTest(0);

            Assert.That(log, Does.Contain("com selftest after revoke activation hr=0x80040154 class not registered"),
                "RED: no 'class not registered' line after the revocation:\n" + log);
        }

        [Test]
        [Description("US3-AC3")]
        public void ShellStartFailure_InjectedFault_RevokesAndExitsWithShellCode()
        {
            var faults = new Dictionary<string, string> { { "WSA_FAULTS", "shell.start_failure:fail" } };
            using (var session = LauncherSession.Start("Debug", null, faults))
            {
                int code = session.WaitForExitCode(StartWait);
                string log = session.ReadLog();

                Assert.That(log, Does.Contain(RevokedLine), "RED: a failed shell start leaves no revocation in the log:\n" + log);
                Assert.That(code, Is.EqualTo(10), "RED: exit code is not the shell's");
            }
        }

        [Test]
        [Description("US3-AC4")]
        public void ComSelfTest_DebugBuild_CallsFourOperationsAndExitsZero()
        {
            var log = RunSelfTest(0);

            AssertInOrder(log,
                "com selftest activation hr=0x00000000",
                "com selftest GetState hr=0x00000000 state=No company",
                "com selftest GetActiveCompany hr=0x00000000 code=\"\" displayName=\"\"",
                "com selftest GetSessionId hr=0x00000000 token=empty",
                "com selftest ListCompanies hr=0x80004001 not implemented",
                RevokedLine,
                "com selftest after revoke activation hr=0x80040154 class not registered",
                "com selftest passed");
        }

        [Test]
        [Description("US3-AC5")]
        public void ComSelfTest_ServiceNotRegistered_ExitsWithSelfTestFailureCode()
        {
            var log = RunSelfTest(12, "--no-com-register");

            Assert.That(log, Does.Contain("com selftest activation failed hr=0x80040154"),
                "RED: the failed activation is not named:\n" + log);
            Assert.That(log, Does.Contain("com selftest failed"), "RED: the self-test does not report its failure:\n" + log);
            Assert.That(log, Does.Not.Contain("com selftest passed"), "RED: a failed self-test reports success:\n" + log);
        }

        [Test]
        [Description("US3-AC7")]
        public void ComOption_WithoutSelfTest_StartsNormallyAndWarns()
        {
            using (var session = LauncherSession.Start("Debug", new[] { "--com" }, null))
            {
                MainOf(session);
                var log = CloseAndReadLog(session);

                Assert.That(log, Does.Contain("--com has no effect without --diagnostics-selftest"),
                    "RED: no warning about the option:\n" + log);
                Assert.That(log, Does.Not.Contain("com selftest "), "RED: the self-test ran:\n" + log);
            }
        }

        [Test]
        [Description("US3-AC8")]
        public void Exit_ServiceNotRegistered_LogsNoRevocationClaim()
        {
            using (var session = LauncherSession.Start("Debug", new[] { "--no-com-register" }, null))
            {
                MainOf(session);
                var log = CloseAndReadLog(session);

                Assert.That(log, Does.Contain("com exit instances=0 the service was not registered"),
                    "RED: the exit line does not say that the service was not registered:\n" + log);
                Assert.That(log, Does.Not.Contain("revoked=true"), "RED: the log claims a revocation:\n" + log);
            }
        }

        // Guard: the shipped source has no company list.
        [Test]
        [Description("US2-AC3")]
        public void ComSelfTest_ShippedSource_CompanyListIsNotImplemented()
        {
            var log = RunSelfTest(0);

            Assert.That(log, Does.Contain("com selftest ListCompanies hr=0x80004001 not implemented"),
                "RED: the company list of the shipped source is not 'not implemented':\n" + log);
        }

        [Test]
        [Description("FR-018")]
        public void ComSelfTest_ProbeSource_ValuesCrossTheComBoundary()
        {
            var log = RunSelfTest(0);

            AssertInOrder(log,
                "com selftest probe activation hr=0x00000000",
                "com selftest probe GetState hr=0x00000000 state=Ready",
                "com selftest probe GetActiveCompany hr=0x00000000 code=\"ALDER\" displayName=\"Alder Workshop\"",
                "com selftest probe GetSessionId hr=0x00000000 token=present",
                "com selftest probe ListCompanies hr=0x00000000 codes=ALDER,BIRCH",
                RevokedLine,
                "com selftest passed");
            Assert.That(log, Does.Not.Contain("TOKEN-ALDER-001"), "RED: the session token is logged:\n" + log);
        }

        [Test]
        [Description("US4-AC1")]
        public void SessionCounters_TwoStatusChecks_LogsTwoActivationsAndTwoReleases()
        {
            using (var session = LauncherSession.Start("Debug", null, null))
            {
                var main = MainOf(session);
                CheckStatus(session, main);
                CheckStatus(session, main);

                Assert.That(DiagnosticsDriver.ChooseDiagnostics(main, "Session counters"), Is.True,
                    "RED: no Diagnostics > Session counters item");

                Assert.That(session.WaitForLogContains("com counters activations=2 releases=2 instances=0", TimeSpan.FromSeconds(5)), Is.True,
                    "RED: no counter line with two activations and two releases:\n" + session.ReadLog());
            }
        }

        // Posts Company > Session status, reads the answer and closes it.
        internal static void CheckStatus(LauncherSession session, Window main)
        {
            DiagnosticsDriver.PostCommand(main, SessionStatusCommandId);
            var box = WaitForMessageBox(session, main, BoxWait);
            Assert.That(box, Is.Not.Null, "RED: no message box within " + BoxWait.TotalSeconds + " s:\n" + session.ReadLog());
            Assert.That(TextOf(box), Is.EqualTo(NoCompanyText), "RED: wrong session status");
            DiagnosticsDriver.DismissDialog(box);

            var deadline = DateTime.UtcNow + BoxWait;
            while (DateTime.UtcNow < deadline
                && (!main.Properties.IsEnabled.Value || WaitForMessageBox(session, main, TimeSpan.FromMilliseconds(1)) != null))
            {
                Thread.Sleep(50);
            }
        }

        // Closes the main window, expects a normal exit and returns the log.
        internal static string CloseAndReadLog(LauncherSession session)
        {
            Assert.That(session.CloseMainWindow(), Is.True, "the main window could not be closed");
            Assert.That(session.WaitForExitCode(StartWait), Is.EqualTo(0), "exit code is not 0:\n" + session.ReadLog());
            return session.ReadLog();
        }

        private static string RunSelfTest(int expectedCode, params string[] extra)
        {
            var args = new[] { "--diagnostics-selftest", "--com" }.Concat(extra).ToArray();
            using (var session = LauncherSession.Start("Debug", args, null))
            {
                int code = session.WaitForExitCode(StartWait);
                string log = session.ReadLog();
                Assert.That(code, Is.EqualTo(expectedCode), "RED: wrong exit code of the self-test:\n" + log);
                return log;
            }
        }

        private static void AssertInOrder(string log, params string[] lines)
        {
            int position = 0;
            foreach (var line in lines)
            {
                int found = log.IndexOf(line, position, StringComparison.Ordinal);
                Assert.That(found, Is.GreaterThanOrEqualTo(0), "RED: missing or out of order: '" + line + "' in the log:\n" + log);
                position = found + line.Length;
            }
        }

        internal static Window MainOf(LauncherSession session)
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

    [TestFixture]
    [Category("UI")]
    public class SessionStatusReleaseTests
    {
        [Test]
        [Description("US3-AC9")]
        public void Release_ExitAfterStatusCheck_LogsRevokedWithNoInstances()
        {
            using (var session = LauncherSession.Start("Release", null, null))
            {
                var main = SessionStatusTests.MainOf(session);
                SessionStatusTests.CheckStatus(session, main);

                var log = SessionStatusTests.CloseAndReadLog(session);

                Assert.That(log, Does.Contain(SessionStatusTests.RevokedLine),
                    "RED: no revocation with zero instances in the Release log:\n" + log);
            }
        }

        // Guard: a Release build does not read the option.
        [Test]
        [Description("US4-AC3")]
        public void Release_NoComRegisterArgument_IsIgnoredAndStatusShowsNoCompany()
        {
            using (var session = LauncherSession.Start("Release", new[] { "--no-com-register" }, null))
            {
                var main = SessionStatusTests.MainOf(session);
                SessionStatusTests.CheckStatus(session, main);

                var log = SessionStatusTests.CloseAndReadLog(session);

                Assert.That(log, Does.Contain("unknown argument ignored: --no-com-register"),
                    "RED: the option is not logged as ignored:\n" + log);
            }
        }

        // Guard: a Release build has no Diagnostics menu.
        [Test]
        [Description("US4-AC4")]
        public void Release_InspectMenus_NoCounterDumpCommand()
        {
            using (var session = LauncherSession.Start("Release", null, null))
            {
                var main = SessionStatusTests.MainOf(session);
                var ids = new List<uint>();
                var captions = new List<string>();

                Collect(GetMenu(main.Properties.NativeWindowHandle.Value), ids, captions);

                Assert.That(ids, Does.Contain((uint)SessionStatusTests.SessionStatusCommandId), "the menu was not read");
                Assert.That(ids, Does.Not.Contain(3000u), "RED: the Release menu sends the counter dump command");
                Assert.That(captions, Does.Not.Contain("Session counters"), "RED: the Release menu offers the counter dump");
            }
        }

        [DllImport("user32.dll")]
        private static extern IntPtr GetMenu(IntPtr window);

        [DllImport("user32.dll")]
        private static extern int GetMenuItemCount(IntPtr menu);

        [DllImport("user32.dll")]
        private static extern IntPtr GetSubMenu(IntPtr menu, int position);

        [DllImport("user32.dll")]
        private static extern uint GetMenuItemID(IntPtr menu, int position);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetMenuString(IntPtr menu, uint item, StringBuilder text, int count, uint flags);

        // Collects the command ids and captions of a menu and its popups.
        private static void Collect(IntPtr menu, List<uint> ids, List<string> captions)
        {
            const uint byPosition = 0x0400;
            for (int position = 0; position < GetMenuItemCount(menu); position++)
            {
                var caption = new StringBuilder(128);
                GetMenuString(menu, (uint)position, caption, caption.Capacity, byPosition);
                captions.Add(caption.ToString());

                var popup = GetSubMenu(menu, position);
                if (popup != IntPtr.Zero)
                {
                    Collect(popup, ids, captions);
                }
                else
                {
                    ids.Add(GetMenuItemID(menu, position));
                }
            }
        }
    }
}
