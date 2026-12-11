using System;

namespace Workshop.Launcher
{
    internal static class Program
    {
        [STAThread]
        internal static int Main(string[] args)
        {
            return Workshop.Bridge.BridgeHost.Run(args);
        }
    }
}
