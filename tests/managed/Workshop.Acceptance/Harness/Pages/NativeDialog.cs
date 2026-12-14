using System;
using System.Globalization;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;

namespace Workshop.Acceptance.Harness
{
    /// <summary>A native dialog or message box; controls are found by resource ID.</summary>
    public class NativeDialog : PageObject
    {
        private readonly IntPtr _handle;

        internal NativeDialog(AppSession session, AutomationElement root)
            : base(session, root)
        {
            _handle = root.Properties.NativeWindowHandle.Value;
        }

        /// <summary>The control with the given resource ID.</summary>
        public AutomationElement Control(int resourceId)
        {
            string id = resourceId.ToString(CultureInfo.InvariantCulture);
            return WaitForElement(cf => cf.ByAutomationId(id), "control " + id);
        }

        /// <summary>The button with the given name.</summary>
        public Button Button(string name)
        {
            return WaitForElement(
                cf => cf.ByControlType(ControlType.Button).And(cf.ByName(name)), "button '" + name + "'").AsButton();
        }

        internal void WaitForClosed()
        {
            Session.WaitFor(() => NativeMethods.IsWindow(_handle) ? null : this, "closed dialog");
        }
    }
}
