using FlaUI.Core.AutomationElements;

namespace Workshop.Acceptance.Harness
{
    /// <summary>A WinForms form; controls are found by their Name.</summary>
    public class ManagedForm : PageObject
    {
        internal ManagedForm(AppSession session, AutomationElement root)
            : base(session, root)
        {
        }

        /// <summary>The control with the given Name.</summary>
        public AutomationElement Control(string name)
        {
            return WaitForElement(cf => cf.ByAutomationId(name), "control " + name);
        }

        /// <summary>The button with the given Name.</summary>
        public Button Button(string name)
        {
            return Control(name).AsButton();
        }

        /// <summary>Presses the button with the given Name and does not wait for what its click does.</summary>
        internal void Press(string name)
        {
            var button = Button(name);
            if (!button.IsEnabled)
            {
                throw new HarnessException("The button " + name + " is disabled.");
            }

            // Not Invoke(): a WinForms button answers it only when its click handler returns, so a modal box would block it.
            NativeMethods.PostSpaceKey(button.Properties.NativeWindowHandle.Value);
        }
    }
}
