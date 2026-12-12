namespace Workshop.Contracts.Interop
{
    /// <summary>Error codes and the generic message shared by the native and managed sides of the boundary.</summary>
    public static class ErrorCodes
    {
        public const int Success = 0;
        public const int Unexpected = 9000;
        public const string UnexpectedMessage = "An unexpected error occurred.";
        public const int MaxMessageLength = 1024;
        public const int ViewOpenFailed = 4001;
    }
}
