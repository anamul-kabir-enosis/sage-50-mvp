namespace Workshop.Contracts.Interop
{
    /// <summary>Native tasks a managed view may request. DiagThrowNative exists in Debug native builds only.</summary>
    public enum TaskId
    {
        ShowMessage = 1,
        DiagThrowNative = 900
    }
}
