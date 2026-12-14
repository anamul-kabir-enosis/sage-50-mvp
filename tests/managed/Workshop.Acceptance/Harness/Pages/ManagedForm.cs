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

        /// <summary>The control with the given Name, or null.</summary>
        public AutomationElement Control(string name)
        {
            return null;
        }

        /// <summary>The button with the given Name, or null.</summary>
        public Button Button(string name)
        {
            return null;
        }
    }
}
