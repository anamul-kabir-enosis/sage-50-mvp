namespace Workshop.Contracts.Interop
{
    /// <summary>Creates managed views on the STA UI thread.</summary>
    public interface IViewFactory
    {
        IManagedView Create(ViewId id, ViewArguments args, INativeTaskInvoker native);
    }
}
