#if WSA_TEST_HOOKS
using System;
using System.Collections.Generic;

namespace Workshop.Contracts.Interop
{
    /// <summary>Named fault points read from WSA_FAULTS.</summary>
    public sealed class FaultPoints
    {
        private static readonly Dictionary<string, string> Known = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "launcher.unhandled_error", "throw" },
            { "launcher.log_folder_unavailable", "fail" },
            { "shell.start_failure", "fail" },
            { "view.hello_open_failure", "throw" },
        };

        private readonly Dictionary<string, string> _points = new Dictionary<string, string>(StringComparer.Ordinal);

        public static FaultPoints Parse(string wsaFaults)
        {
            var result = new FaultPoints();
            if (string.IsNullOrWhiteSpace(wsaFaults))
            {
                return result;
            }
            foreach (string entry in wsaFaults.Split(','))
            {
                int colon = entry.IndexOf(':');
                if (colon < 0)
                {
                    continue;
                }
                string name = entry.Substring(0, colon).Trim();
                string action = entry.Substring(colon + 1).Trim();
                string expected;
                if (Known.TryGetValue(name, out expected) && expected == action)
                {
                    result._points[name] = action;
                }
            }
            return result;
        }

        internal static bool IsStartupPoint(string name)
        {
            return name != null && Known.ContainsKey(name);
        }

        public string GetAction(string name)
        {
            string action;
            return name != null && _points.TryGetValue(name, out action) ? action : null;
        }

        public bool Has(string name)
        {
            return name != null && _points.ContainsKey(name);
        }
    }
}
#endif
