#if WSA_TEST_HOOKS
namespace Workshop.Contracts.Testing
{
    /// <summary>Test-supplied database effects of the fault modes; Workshop.Contracts has no database code.</summary>
    public interface IFaultEffects
    {
        void Hold(FaultContext context);

        void DropConnection(FaultContext context);

        void AlterCreator(FaultContext context);

        void Reset();
    }
}
#endif
