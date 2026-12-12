namespace Workshop.Contracts.Interop
{
    /// <summary>Process exit codes of the launcher. The launcher returns the shell's code unchanged.</summary>
    public static class ExitCodes
    {
        public const int Success = 0;
        public const int UnhandledLauncherError = 1;
        public const int ShellStartFailure = 10;
        public const int ShellLoadFailure = 11;
        public const int SelfTestFailure = 12;
    }
}
