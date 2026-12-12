namespace Workshop.Contracts.Interop
{
    /// <summary>A code and message pair that crossed the boundary. Message is never null.</summary>
    public struct ErrorResult
    {
        public int Code;
        public string Message;
    }
}
