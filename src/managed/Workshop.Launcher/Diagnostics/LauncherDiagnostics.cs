#if DEBUG
using Workshop.Contracts.Interop;

namespace Workshop.Launcher.Diagnostics
{
    /// <summary>Debug-only diagnostics hook: logs every native error that reaches managed code.</summary>
    internal sealed class LauncherDiagnostics : IDiagnostics
    {
        private readonly IInteropLog _log;

        internal LauncherDiagnostics(IInteropLog log)
        {
            _log = log;
        }

        public void OnNativeError(InteropException e)
        {
            _log.Info("managed-received code=" + e.Code + " message=" + e.Message);
        }
    }
}
#endif
