using System;
using System.Collections.Generic;
using System.Threading;
using Workshop.Bridge;
using Workshop.Contracts.Interop;

namespace Workshop.Launcher
{
    internal static class LauncherRunner
    {
        internal static int Run(string[] args)
        {
#if DEBUG
            const bool isDebug = true;
            string faultsEnv = Environment.GetEnvironmentVariable("WSA_FAULTS");
#else
            const bool isDebug = false;
            string faultsEnv = null;
#endif
            var warnings = new List<string>();
            StartInfo startInfo = StartInfoParser.Parse(args, isDebug, faultsEnv, warnings);

            using (LauncherLog log = LauncherLog.Open(startInfo.Faults.Has("launcher.log_folder_unavailable")))
            {
                log.Info("process-start");
                log.AttachFirstChanceLogging();
                log.Info("[trace] CP01 Program.Main");
                foreach (string warning in warnings)
                {
                    log.Warn(warning);
                }

                ApartmentState apartment = Thread.CurrentThread.GetApartmentState();
                log.Info("apartment " + apartment);
                try
                {
                    if (apartment != ApartmentState.STA)
                    {
                        throw new InvalidOperationException("The launcher thread is not STA: " + apartment);
                    }
                    if (startInfo.Faults.Has("launcher.unhandled_error"))
                    {
                        throw new InvalidOperationException("Injected launcher failure (launcher.unhandled_error)");
                    }
#if DEBUG
                    IViewFactory viewFactory = new Diagnostics.HelloViewFactory(startInfo.Faults, log);
#else
                    IViewFactory viewFactory = null;
#endif
                    int code = BridgeHost.Run(startInfo, viewFactory, log, null);
                    log.Info("shell-exit code=" + code);
                    return code;
                }
                catch (Exception e)
                {
                    log.Error("unhandled launcher error: " + e);
                    return ExitCodes.UnhandledLauncherError;
                }
            }
        }
    }
}
