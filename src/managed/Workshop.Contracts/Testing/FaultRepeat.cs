#if WSA_TEST_HOOKS
using System;

namespace Workshop.Contracts.Testing
{
    /// <summary>Runs a fault scenario a fixed number of times with a reset before each repeat.</summary>
    public static class FaultRepeat
    {
        public const int FixedCount = 20;

        public static void Run(Action<int> reset, Action<int> body, int count = FixedCount)
        {
            if (body == null)
            {
                throw new ArgumentNullException(nameof(body));
            }

            if (count < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(count));
            }

            for (int repeat = 1; repeat <= count; repeat++)
            {
                try
                {
                    FaultPoints.ResetBarriers();
                    FaultPoints.Effects?.Reset();
                    reset?.Invoke(repeat);
                    body(repeat);
                }
                catch (Exception e)
                {
                    FaultPoints.Write("fault repeat " + repeat + " of " + count + " failed: " + e.GetType().Name + ": " + e.Message, true);
                    throw;
                }
            }
        }
    }
}
#endif
