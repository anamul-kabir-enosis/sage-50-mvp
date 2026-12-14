using System;
using FlaUI.Core.AutomationElements;

namespace Workshop.Acceptance.Harness
{
    /// <summary>The main window of the application.</summary>
    public sealed class MainWindow : PageObject
    {
        internal MainWindow(AppSession session, AutomationElement root)
            : base(session, root)
        {
        }

        /// <summary>The window title.</summary>
        public string Title => Root.Properties.Name.ValueOrDefault ?? string.Empty;

        /// <summary>The session state shown in status bar pane 0.</summary>
        public string SessionState
        {
            get
            {
                var bar = WaitForElement(cf => cf.ByClassName("msctls_statusbar32"), "status bar");
                return NativeMethods.ReadWindowText(bar.Properties.NativeWindowHandle.Value);
            }
        }

        /// <summary>Chooses a menu command by its captions.</summary>
        public void Choose(string menu, string command)
        {
            IntPtr window = Root.Properties.NativeWindowHandle.Value;
            // A modal box disables the main window; a user could not use its menu then.
            Session.WaitFor(() => NativeMethods.IsWindowEnabled(window) ? this : null, "enabled main window");
            IntPtr bar = NativeMethods.GetMenu(window);
            int popupPosition = NativeMethods.FindMenuItem(bar, menu);
            IntPtr popup = NativeMethods.GetSubMenu(bar, popupPosition);
            int itemPosition = NativeMethods.FindMenuItem(popup, command);
            if (!NativeMethods.IsMenuItemEnabled(window, popup, popupPosition, itemPosition))
            {
                throw new HarnessException("The menu command '" + menu + " > " + command + "' is disabled.");
            }

            // Sent as a message, not clicked: a click would land on whatever window is in front of this one.
            NativeMethods.PostCommand(window, NativeMethods.GetMenuItemID(popup, itemPosition));
        }

        /// <summary>Opens the Hello diagnostic.</summary>
        public HelloFormPage OpenHello()
        {
            Choose("Diagnostics", "Hello");
            return new HelloFormPage(Session, WaitForManagedForm(HelloFormPage.FormId).Root);
        }
    }
}
