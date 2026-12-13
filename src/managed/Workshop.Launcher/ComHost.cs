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
            bool comOption = Array.IndexOf(args, "--com") >= 0;
            bool selfTest = comOption && Array.IndexOf(args, "--diagnostics-selftest") >= 0;
            bool checksPassed = true;
#endif
            bool stopped = false;
            int code;
            SessionStatusBridge.Start(log, registerService);
            try
            {
#if DEBUG
                if (selfTest)
                {
                    checksPassed = SessionStatusBridge.RunSelfTest();
                }
                else if (comOption)
                {
                    log.Warn("--com has no effect without --diagnostics-selftest");
                }
#endif
                code = runShell();
            }
            finally
            {
                stopped = SessionStatusBridge.Stop();
            }
#if DEBUG
            if (selfTest)
            {
                bool revoked = SessionStatusBridge.VerifyRevoked();
                if (checksPassed && revoked && stopped)
                {
                    log.Info("com selftest passed");
                }
                else
                {
                    log.Error("com selftest failed");
                    // A failed check keeps the exit code of a failed shell; an unclean stop does not.
                    if (code == 0 || !stopped)
                    {
                        return ExitCodes.SelfTestFailure;
                    }
                }
            }
#endif
            return code;
        }
    }
}
