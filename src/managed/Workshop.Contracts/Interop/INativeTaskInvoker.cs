namespace Workshop.Contracts.Interop
{
    /// <summary>Runs a native task. Throws InteropException when native code returned a failure.</summary>
    public interface INativeTaskInvoker
    {
        void Run(TaskRequest request);
    }
}
