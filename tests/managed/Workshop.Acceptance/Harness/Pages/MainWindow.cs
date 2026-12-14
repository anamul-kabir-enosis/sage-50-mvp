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
        public string Title => string.Empty;

        /// <summary>The session state shown in status bar pane 0.</summary>
        public string SessionState => string.Empty;

        /// <summary>Chooses a menu command by its captions.</summary>
        public void Choose(string menu, string command)
        {
        }

        /// <summary>Opens the Hello diagnostic.</summary>
        public HelloFormPage OpenHello()
        {
            return new HelloFormPage(Session, null);
        }
    }
}
