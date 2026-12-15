#if WSA_TEST_HOOKS
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using Workshop.Contracts.Interop;

namespace Workshop.Contracts.Testing
{
    /// <summary>Named fault points that WSA_FAULTS switches on in test builds.</summary>
    public static class FaultPoints
    {
        /// <summary>The error code of an injected fault.</summary>
        public const int InjectedFaultCode = 9001;

        private const int BlockMilliseconds = 30000;
        private const string FailAction = "fail";
        private const string DelayPrefix = "delay:";
        private const string BlockPrefix = "block:";

        /// <summary>The known fault point names.</summary>
        public static IReadOnlyList<string> Names { get; } = Array.AsReadOnly(new[]
        {
            "provision.after_create_db",
            "provision.before_ready",
            "posting.after_stock_write",
            "posting.before_commit",
            "item.before_commit",
            "open.after_native_connect",
            "open.after_managed_connect",
            "close.during_critical_write",
            "diag.selftest",
        });

        /// <summary>Where fault log lines go; null writes to Trace.</summary>
        public static IInteropLog Log { get; set; }

        /// <summary>Applies the fault configured for the point, if any.</summary>
        public static void Reach(string point)
        {
            string action = FindAction(point);
            if (action == null)
            {
                return;
            }

            string prefix = "fault " + point + " side=managed";
            Write(prefix + " action=" + action + " reached", false);

            bool failed = action == FailAction;
            if (!failed)
            {
                int milliseconds;
                if (TryParseDelay(action, out milliseconds))
                {
                    Thread.Sleep(milliseconds);
                }
                else
                {
                    failed = !WaitForRelease(action.Substring(BlockPrefix.Length));
                }

                Write(prefix + " left", false);
            }

            if (failed)
            {
                Write(prefix + " code=9001", true);
                throw new InteropException(InjectedFaultCode, "Injected fault at " + point + ".");
            }
        }

        // The last valid entry of the point wins.
        private static string FindAction(string point)
        {
            string setting = Environment.GetEnvironmentVariable("WSA_FAULTS");
            if (setting == null || !Names.Contains(point, StringComparer.Ordinal))
            {
                return null;
            }

            string found = null;
            foreach (string part in setting.Split(','))
            {
                string entry = part.Trim();
                int colon = entry.IndexOf(':');
                if (colon < 0 || !string.Equals(entry.Substring(0, colon), point, StringComparison.Ordinal))
                {
                    continue;
                }

                string action = entry.Substring(colon + 1);
                if (IsValid(action))
                {
                    found = action;
                }
            }

            return found;
        }

        private static bool IsValid(string action)
        {
            int milliseconds;
            return action == FailAction
                || TryParseDelay(action, out milliseconds)
                || (action.Length > BlockPrefix.Length && action.StartsWith(BlockPrefix, StringComparison.Ordinal));
        }

        // Digits only, at most int.MaxValue, as the native side reads it.
        private static bool TryParseDelay(string action, out int milliseconds)
        {
            milliseconds = 0;
            return action.StartsWith(DelayPrefix, StringComparison.Ordinal)
                && int.TryParse(action.Substring(DelayPrefix.Length), NumberStyles.None, CultureInfo.InvariantCulture, out milliseconds);
        }

        // False when the event does not exist or is not signalled in time.
        private static bool WaitForRelease(string eventName)
        {
            EventWaitHandle release = null;
            try
            {
                EventWaitHandle.TryOpenExisting(eventName, out release);
            }
            catch (Exception e) when (e is ArgumentException || e is IOException || e is UnauthorizedAccessException)
            {
                Write("fault event '" + eventName + "' cannot be opened: " + e.Message, true);
            }

            if (release == null)
            {
                Thread.Sleep(BlockMilliseconds);
                return false;
            }

            using (release)
            {
                return release.WaitOne(BlockMilliseconds);
            }
        }

        private static void Write(string text, bool warning)
        {
            IInteropLog log = Log;
            if (log == null)
            {
                Trace.WriteLine(text);
            }
            else if (warning)
            {
                log.Warn(text);
            }
            else
            {
                log.Info(text);
            }
        }
    }
}
#endif
