using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace Workshop.Acceptance.Harness
{
    internal static class NativeMethods
    {
        private const int ThreadSuspendResume = 0x0002;
        private const uint WmGetText = 0x000D;
        private const uint SmtoAbortIfHung = 0x0002;
        private const uint WmCommand = 0x0111;
        private const uint WmKeyDown = 0x0100;
        private const uint WmKeyUp = 0x0101;
        private const int VkSpace = 0x20;
        private const uint WmInitMenuPopup = 0x0117;
        private const uint MfByPosition = 0x0400;
        private const uint MfGrayedOrDisabled = 0x0003;

        /// <summary>Suspends every thread of the process, so that it stops answering (US1-AC5).</summary>
        internal static void SuspendProcess(int processId)
        {
            int suspended = 0;
            using (var process = Process.GetProcessById(processId))
            {
                foreach (ProcessThread thread in process.Threads)
                {
                    IntPtr handle = OpenThread(ThreadSuspendResume, false, thread.Id);
                    if (handle == IntPtr.Zero)
                    {
                        continue; // the thread ended after the list was read
                    }

                    try
                    {
                        if (SuspendThread(handle) != -1)
                        {
                            suspended++;
                        }
                    }
                    finally
                    {
                        CloseHandle(handle);
                    }
                }
            }

            if (suspended == 0)
            {
                throw new HarnessException("No thread of process " + processId + " could be suspended.");
            }
        }

        /// <summary>The window text (WM_GETTEXT); a status bar answers with the text of pane 0.</summary>
        internal static string ReadWindowText(IntPtr window)
        {
            var text = new StringBuilder(256);
            IntPtr result;
            if (SendMessageTimeout(window, WmGetText, (IntPtr)text.Capacity, text, SmtoAbortIfHung, 5000, out result) == IntPtr.Zero)
            {
                throw new HarnessException("The window did not answer a request for its text.");
            }

            return text.ToString();
        }

        /// <summary>The position of the menu item with this caption, ignoring its mnemonic and accelerator text.</summary>
        internal static int FindMenuItem(IntPtr menu, string caption)
        {
            var text = new StringBuilder(256);
            for (int position = 0; position < GetMenuItemCount(menu); position++)
            {
                text.Clear();
                GetMenuString(menu, (uint)position, text, text.Capacity, MfByPosition);
                if (text.ToString().Split('\t')[0].Replace("&", string.Empty) == caption)
                {
                    return position;
                }
            }

            throw new HarnessException("The menu has no item '" + caption + "'.");
        }

        /// <summary>Lets the window update a popup menu as opening it does, then says whether the item is enabled.</summary>
        internal static bool IsMenuItemEnabled(IntPtr window, IntPtr popup, int popupPosition, int itemPosition)
        {
            IntPtr result;
            if (SendMessageTimeout(window, WmInitMenuPopup, popup, (IntPtr)popupPosition, SmtoAbortIfHung, 5000, out result)
                == IntPtr.Zero)
            {
                throw new HarnessException("The window did not answer a request to update its menu.");
            }

            return (GetMenuState(popup, (uint)itemPosition, MfByPosition) & MfGrayedOrDisabled) == 0;
        }

        /// <summary>Sends the command a menu item sends.</summary>
        internal static void PostCommand(IntPtr window, int commandId)
        {
            if (!PostMessage(window, WmCommand, (IntPtr)commandId, IntPtr.Zero))
            {
                throw new HarnessException("The menu command could not be sent to the window.");
            }
        }

        /// <summary>Presses and releases the space bar on a control, which needs neither focus nor the foreground.</summary>
        internal static void PostSpaceKey(IntPtr control)
        {
            // lParam: repeat count 1 and the space-bar scan code; the release also sets the previous-state and transition bits.
            if (!PostMessage(control, WmKeyDown, (IntPtr)VkSpace, (IntPtr)0x00390001)
                || !PostMessage(control, WmKeyUp, (IntPtr)VkSpace, new IntPtr(unchecked((int)0xC0390001))))
            {
                throw new HarnessException("The key press could not be sent to the control.");
            }
        }

        [DllImport("user32.dll")]
        internal static extern bool IsWindow(IntPtr window);

        [DllImport("user32.dll")]
        internal static extern bool IsWindowEnabled(IntPtr window);

        [DllImport("user32.dll")]
        internal static extern IntPtr GetMenu(IntPtr window);

        [DllImport("user32.dll")]
        internal static extern IntPtr GetSubMenu(IntPtr menu, int position);

        [DllImport("user32.dll")]
        internal static extern int GetMenuItemID(IntPtr menu, int position);

        [DllImport("user32.dll")]
        private static extern int GetMenuItemCount(IntPtr menu);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetMenuString(IntPtr menu, uint item, StringBuilder text, int count, uint flags);

        [DllImport("user32.dll")]
        private static extern uint GetMenuState(IntPtr menu, uint item, uint flags);

        [DllImport("user32.dll")]
        private static extern bool PostMessage(IntPtr window, uint message, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessageTimeout(
            IntPtr window, uint message, IntPtr wParam, IntPtr lParam, uint flags, uint timeoutMilliseconds, out IntPtr result);

        [DllImport("kernel32.dll")]
        private static extern IntPtr OpenThread(int access, bool inheritHandle, int threadId);

        [DllImport("kernel32.dll")]
        private static extern int SuspendThread(IntPtr thread);

        [DllImport("kernel32.dll")]
        private static extern bool CloseHandle(IntPtr handle);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessageTimeout(
            IntPtr window, uint message, IntPtr wParam, StringBuilder lParam, uint flags, uint timeoutMilliseconds, out IntPtr result);
    }
}
