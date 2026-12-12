namespace Workshop.Contracts.Interop
{
    /// <summary>Debug-only diagnostics hook.</summary>
    public interface IDiagnostics
    {
        void OnNativeError(InteropException e);
    }
}
