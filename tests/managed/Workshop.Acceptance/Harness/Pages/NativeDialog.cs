using FlaUI.Core.AutomationElements;

namespace Workshop.Acceptance.Harness
{
    /// <summary>A native dialog or message box; controls are found by resource ID.</summary>
    public class NativeDialog : PageObject
    {
        internal NativeDialog(AppSession session, AutomationElement root)
            : base(session, root)
        {
        }

        /// <summary>The control with the given resource ID, or null.</summary>
        public AutomationElement Control(int resourceId)
        {
            return null;
        }

        /// <summary>The button with the given name, or null.</summary>
        public Button Button(string name)
        {
            return null;
        }
    }
}
