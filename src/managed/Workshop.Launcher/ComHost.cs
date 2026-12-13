using System;
using Workshop.Bridge;
using Workshop.Contracts.Interop;

namespace Workshop.Launcher
{
    /// <summary>Keeps the session-status service registered while the shell runs.</summary>
    internal static class ComHost
    {
        /// <summary>Returns the arguments without the options of the service (Debug builds only).</summary>
        internal static string[] TakeOptions(string[] args)
        {
#if DEBUG
            return Array.FindAll(args, arg => arg != "--com" && arg != "--no-com-register");
#else
            return args;
#endif
        }

        /// <summary>Registers the service, runs the shell and revokes the service.</summary>
        internal static int Run(string[] args, IInteropLog log, Func<int> runShell)
        {
            bool registerService = true;
#if DEBUG
            registerService = Array.IndexOf(args, "--no-com-register") < 0;
#endif
            SessionStatusBridge.Start(log, registerService);
            try
            {
#if DEBUG
                if (Array.IndexOf(args, "--com") >= 0 && Array.IndexOf(args, "--diagnostics-selftest") >= 0)
                {
                    SessionStatusBridge.RunSelfTest();
                }
#endif
                return runShell();
            }
            finally
            {
                SessionStatusBridge.Stop();
            }
        }
    }
}
