using System;
using System.Collections.Generic;
using System.Threading;
using System.Windows.Forms;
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
#else
            const bool isDebug = false;
#endif
#if WSA_TEST_HOOKS
            string faultsEnv = Environment.GetEnvironmentVariable("WSA_FAULTS");
#else
            string faultsEnv = null;
#endif
            var warnings = new List<string>();
            StartInfo startInfo = StartInfoParser.Parse(ComHost.TakeOptions(args), isDebug, faultsEnv, warnings);

#if WSA_TEST_HOOKS
            bool simulateFolderUnavailable = startInfo.Faults.Has("launcher.log_folder_unavailable");
#else
            const bool simulateFolderUnavailable = false;
#endif
            using (LauncherLog log = LauncherLog.Open(simulateFolderUnavailable))
            {
#if WSA_TEST_HOOKS
                Workshop.Contracts.Testing.FaultPoints.Log = log;
#endif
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
#if WSA_TEST_HOOKS
                    if (startInfo.Faults.Has("launcher.unhandled_error"))
                    {
                        throw new InvalidOperationException("Injected launcher failure (launcher.unhandled_error)");
                    }
#endif
#if DEBUG
#if WSA_TEST_HOOKS
                    IViewFactory viewFactory = new Diagnostics.HelloViewFactory(startInfo.Faults, log);
#else
                    IViewFactory viewFactory = new Diagnostics.HelloViewFactory(log);
#endif
                    IDiagnostics diagnostics = new Diagnostics.LauncherDiagnostics(log);
#else
                    IViewFactory viewFactory = null;
                    IDiagnostics diagnostics = null;
#endif
                    GuardedHandler.Log = log;
                    Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
                    Application.ThreadException += (sender, threadArgs) => GuardedHandler.Report(threadArgs.Exception);
                    int code = ComHost.Run(args, log, () => BridgeHost.Run(startInfo, viewFactory, log, diagnostics));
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
