using System;
using Workshop.Bridge;
using Workshop.Contracts.Interop;

namespace Workshop.Launcher
{
    /// <summary>Wraps managed UI handlers so no exception escapes: it is translated, reported to the native shell and logged.</summary>
    internal static class GuardedHandler
    {
        internal static IInteropLog Log { get; set; }

        internal static EventHandler Wrap(EventHandler handler)
        {
            return (sender, args) =>
            {
                try
                {
                    handler(sender, args);
                }
                catch (Exception e)
                {
                    Report(e);
                }
            };
        }

        internal static void Report(Exception e)
        {
            try
            {
                ErrorResult result = ErrorTranslator.FromException(e);
                Log?.Error("managed exception " + e.GetType().Name + ": " + e.Message);
                BridgeHost.ReportError(result);
                Log?.Info("native-received code=" + result.Code + " message=" + result.Message);
            }
            catch (Exception)
            {
                // Reporting must never throw back into the message loop.
            }
        }
    }
}
