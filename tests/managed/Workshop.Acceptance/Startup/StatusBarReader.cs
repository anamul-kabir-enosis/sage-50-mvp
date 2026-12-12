using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

namespace Workshop.Acceptance.Startup
{
    /// <summary>Reads the first pane text of a Win32 status bar: the control answers WM_GETTEXT with pane 0 (UI Automation exposes none).</summary>
    internal static class StatusBarReader
    {
        private const int WM_GETTEXT = 0x000D;

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr hwnd, int message, IntPtr wParam, StringBuilder lParam);

        internal static IList<string> ReadPanes(IntPtr statusBarHandle)
        {
            var text = new StringBuilder(256);
            SendMessage(statusBarHandle, WM_GETTEXT, (IntPtr)text.Capacity, text);
            return new List<string> { text.ToString() };
        }
    }
}
