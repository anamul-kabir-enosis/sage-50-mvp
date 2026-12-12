namespace Workshop.Contracts.Interop
{
    /// <summary>Log sink used across the boundary.</summary>
    public interface IInteropLog
    {
        void Info(string text);

        void Warn(string text);

        void Error(string text);
    }
}
