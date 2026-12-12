using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using FlaUI.UIA3;

namespace Workshop.Acceptance.Startup
{
    /// <summary>Drives the Diagnostics menu and finds the Hello form and the native message boxes of one launcher process.</summary>
    internal static class DiagnosticsDriver
    {
        internal const string HelloFormId = "HelloForm";
        internal const string NativeCallbackButtonId = "HelloForm_NativeCallbackButton";
        internal const string RaiseErrorButtonId = "HelloForm_RaiseErrorButton";
        internal const string RaiseUnexpectedButtonId = "HelloForm_RaiseUnexpectedButton";
        internal const string CloseButtonId = "HelloForm_CloseButton";
        internal const string InfoBoxCaption = "Workshop Accounting";
        internal const string ErrorBoxCaption = "Workshop Accounting \u2014 Error";

        private const uint GW_OWNER = 4;

        [DllImport("user32.dll")]
        private static extern IntPtr GetWindow(IntPtr hwnd, uint command);

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern bool PostMessage(IntPtr hwnd, uint message, IntPtr wParam, IntPtr lParam);

        /// <summary>Posts the command a menu item sends (WM_COMMAND); used where a second menu pass is not reliable under UI Automation.</summary>
        internal static void PostCommand(Window main, int commandId)
        {
            PostMessage(main.Properties.NativeWindowHandle.Value, 0x0111, (IntPtr)commandId, IntPtr.Zero);
        }

        internal static IntPtr OwnerOf(Window window)
        {
            return GetWindow(window.Properties.NativeWindowHandle.Value, GW_OWNER);
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetWindowText(IntPtr hwnd, System.Text.StringBuilder text, int count);

        internal static IntPtr ForegroundHandle()
        {
            return GetForegroundWindow();
        }

        internal static string ForegroundTitle()
        {
            var text = new System.Text.StringBuilder(256);
            GetWindowText(GetForegroundWindow(), text, text.Capacity);
            return text.ToString();
        }

        internal static AutomationElement[] TopLevelWindows(LauncherSession session, Window main)
        {
            // UI Automation lists an owned window under its owner, so look under the desktop and under the main window.
            return main.Automation.GetDesktop().FindAllChildren(cf => cf.ByControlType(ControlType.Window))
                .Concat(main.FindAllChildren(cf => cf.ByControlType(ControlType.Window)))
                .Where(w => w.Properties.ProcessId.ValueOrDefault == session.ProcessId)
                .GroupBy(w => w.Properties.NativeWindowHandle.ValueOrDefault)
                .Select(g => g.First())
                .ToArray();
        }

        internal static bool ChooseDiagnostics(Window main, string item)
        {
            var top = main.FindFirstDescendant(cf => cf.ByName("Diagnostics"));
            if (top == null)
            {
                return false;
            }
            for (int attempt = 0; attempt < 3; attempt++)
            {
                main.SetForeground();
                Thread.Sleep(300);
                top.Click();
                var deadline = DateTime.UtcNow + TimeSpan.FromSeconds(2);
                do
                {
                    var entry = main.Automation.GetDesktop().FindFirstDescendant(
                        cf => cf.ByName(item).And(cf.ByControlType(ControlType.MenuItem)));
                    if (entry != null)
                    {
                        entry.Click();
                        return true;
                    }
                    Thread.Sleep(100);
                } while (DateTime.UtcNow < deadline);
            }
            return false;
        }

        internal static Window WaitForHelloForm(LauncherSession session, Window main, TimeSpan timeout)
        {
            return WaitForWindow(session, main, timeout, w => w.Properties.AutomationId.ValueOrDefault == HelloFormId);
        }

        internal static Window WaitForDialog(LauncherSession session, Window main, string caption, TimeSpan timeout)
        {
            return WaitForWindow(session, main, timeout,
                w => w.Properties.ClassName.ValueOrDefault == "#32770" && w.Properties.Name.ValueOrDefault == caption);
        }

        internal static int CountHelloForms(LauncherSession session, Window main)
        {
            return TopLevelWindows(session, main).Count(w => w.Properties.AutomationId.ValueOrDefault == HelloFormId);
        }

        internal static bool WaitForNoHelloForm(LauncherSession session, Window main, TimeSpan timeout)
        {
            var deadline = DateTime.UtcNow + timeout;
            while (DateTime.UtcNow < deadline)
            {
                if (CountHelloForms(session, main) == 0)
                {
                    return true;
                }
                Thread.Sleep(100);
            }
            return false;
        }

        internal static Window OpenHello(LauncherSession session, Window main)
        {
            if (!ChooseDiagnostics(main, "Hello"))
            {
                return null;
            }
            return WaitForHelloForm(session, main, TimeSpan.FromSeconds(10));
        }

        internal static void DismissDialog(Window dialog)
        {
            var ok = dialog.FindFirstDescendant(cf => cf.ByControlType(ControlType.Button));
            ok?.AsButton().Invoke();
        }

        private static Window WaitForWindow(LauncherSession session, Window main, TimeSpan timeout, Func<AutomationElement, bool> match)
        {
            var deadline = DateTime.UtcNow + timeout;
            while (DateTime.UtcNow < deadline && !session.HasExited)
            {
                try
                {
                    var found = TopLevelWindows(session, main).FirstOrDefault(match);
                    if (found != null)
                    {
                        return found.AsWindow();
                    }
                }
                catch (Exception)
                {
                    // the window tree is changing; retry until the deadline
                }
                Thread.Sleep(100);
            }
            return null;
        }
    }
}
