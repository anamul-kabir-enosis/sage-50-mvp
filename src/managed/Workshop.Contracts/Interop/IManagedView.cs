using System;

namespace Workshop.Contracts.Interop
{
    /// <summary>A managed view the bridge shows, activates and closes without knowing its UI type.</summary>
    public interface IManagedView
    {
        event EventHandler Closed;

        void Show(IntPtr ownerFrame);

        void Activate();

        void Close();
    }
}
