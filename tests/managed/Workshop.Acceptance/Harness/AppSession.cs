namespace Workshop.Acceptance.Harness
{
    /// <summary>One running instance of the application, started by a <see cref="CheckScope"/>.</summary>
    public sealed class AppSession
    {
        internal AppSession()
        {
        }

        /// <summary>The process ID of the instance.</summary>
        public int ProcessId => 0;

        /// <summary>Whether the instance has ended.</summary>
        public bool HasExited => false;

        /// <summary>Waits for the main window of this instance.</summary>
        public MainWindow WaitForMainWindow()
        {
            return new MainWindow(this, null);
        }

        /// <summary>Asks the instance to close.</summary>
        public void RequestClose()
        {
        }

        /// <summary>Waits for the instance to end and returns its exit code.</summary>
        public int WaitForExit()
        {
            return -1;
        }

        /// <summary>The application log of this instance.</summary>
        public string ReadLog()
        {
            return string.Empty;
        }
    }
}
