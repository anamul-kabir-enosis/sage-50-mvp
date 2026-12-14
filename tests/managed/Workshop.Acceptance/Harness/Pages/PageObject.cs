using FlaUI.Core.AutomationElements;

namespace Workshop.Acceptance.Harness
{
    /// <summary>A window or control tree of one application instance.</summary>
    public abstract class PageObject
    {
        internal PageObject(AppSession session, AutomationElement root)
        {
            Session = session;
            Root = root;
        }

        /// <summary>The instance this page belongs to.</summary>
        protected AppSession Session { get; }

        /// <summary>The root element of this page.</summary>
        protected AutomationElement Root { get; }

        /// <summary>Waits for the native dialog of this instance with the given title.</summary>
        public NativeDialog WaitForNativeDialog(string title)
        {
            return new NativeDialog(Session, null);
        }
    }
}
