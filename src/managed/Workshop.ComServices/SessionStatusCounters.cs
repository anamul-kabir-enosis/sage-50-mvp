using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;
using Workshop.Contracts.Interop;

namespace Workshop.ComServices
{
    internal sealed class SessionStatusCounters
    {
        private readonly List<object> _instances = new List<object>();
        private int _activations;
        private int _releases;

        internal int Instances
        {
            get
            {
                DropReleased();
                return _instances.Count;
            }
        }

        internal void Add(object instance)
        {
            DropReleased();
            _instances.Add(instance);
            _activations++;
        }

        internal void Write(IInteropLog log)
        {
            DropReleased();
            log?.Info(string.Format(
                CultureInfo.InvariantCulture,
                "com counters activations={0} releases={1} instances={2}",
                _activations,
                _releases,
                _instances.Count));
        }

        internal void Clear()
        {
            _instances.Clear();
            _activations = 0;
            _releases = 0;
        }

        private void DropReleased()
        {
            _releases += _instances.RemoveAll(IsReleased);
        }

        // Release returns the wrapper's count without the reference of this probe: 0 means no caller holds the instance.
        private static bool IsReleased(object instance)
        {
            IntPtr unknown = Marshal.GetIUnknownForObject(instance);
            return Marshal.Release(unknown) == 0;
        }
    }
}
