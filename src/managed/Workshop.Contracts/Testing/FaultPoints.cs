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
        private const int MinimumParties = 2;
        private const int MaximumParties = 16;
        private const string FailAction = "fail";
        private const string DelayPrefix = "delay:";
        private const string BlockPrefix = "block:";
        private const string AfterCreatePoint = "provision.after_create_db";
        private const string MigratePoint = "provision.migrate";
        private const string ValidatePoint = "provision.validate";
        private const string BarrierPoint = "provision.reserve_barrier";
        private const string RefusalPoint = "provision.catalog_refusal";

        private static readonly string[] AfterCreateModes = { "hold", "fail_and_hold", "drop_connection", "alter_creator", "timeout", "hang" };
        private static readonly string[] StepModes = { "hold", "drop_connection", "timeout", "hang" };
        private static readonly string[] ValidateConsumerModes = { "schema_version", "missing_mapping", "identity_mismatch" };

        private static readonly object ReportGate = new object();
        private static readonly HashSet<string> Reported = new HashSet<string>(StringComparer.Ordinal);
        private static string _reportedSetting;
        private static IInteropLog _log;

        private static readonly object BarrierGate = new object();
        private static readonly Dictionary<string, BarrierState> Barriers = new Dictionary<string, BarrierState>(StringComparer.Ordinal);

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
            "provision.migrate",
            "provision.validate",
            "provision.reserve_barrier",
            "provision.catalog_refusal",
        });

        /// <summary>Where fault log lines go; null writes to Trace.</summary>
        public static IInteropLog Log
        {
            get
            {
                return _log;
            }

            set
            {
                lock (ReportGate)
                {
                    _log = value;
                    _reportedSetting = null;
                }
            }
        }

        /// <summary>The test-supplied database effects; null when none is registered.</summary>
        public static IFaultEffects Effects { get; set; }

        /// <summary>Applies the fault configured for the point, if any.</summary>
        public static void Reach(string point)
        {
            Reach(point, null);
        }

        /// <summary>Applies the fault configured for the point, with a context for the database modes.</summary>
        public static void Reach(string point, FaultContext context)
        {
            string action = FindAction(point);
            if (action == null)
            {
                return;
            }

            string mode = ModeOf(action);
            if (Array.IndexOf(ValidateConsumerModes, mode) >= 0)
            {
                return;
            }

            string prefix = "fault " + point + " side=managed";
            Write(prefix + " action=" + action + " reached", false);

            bool failed = false;
            switch (mode)
            {
                case FailAction:
                    failed = true;
                    break;
                case "delay":
                    int milliseconds;
                    TryParseDelay(action, out milliseconds);
                    Thread.Sleep(milliseconds);
                    break;
                case "block":
                    failed = !WaitForRelease(action.Substring(BlockPrefix.Length));
                    break;
                case "hold":
                case "fail_and_hold":
                case "drop_connection":
                case "alter_creator":
                    failed = !ApplyEffect(point, mode, context ?? new FaultContext(null, Guid.Empty)) || mode == "fail_and_hold";
                    break;
                case "timeout":
                    Write(prefix + " timeout", true);
                    throw new FaultTimeoutException("Injected timeout at " + point + ".");
                case "hang":
                    failed = !Hang(context, point, prefix);
                    break;
                case "barrier":
                    failed = !WaitAtBarrier(point, ParseParties(action));
                    break;
            }

            if (mode != FailAction)
            {
                Write(prefix + " left", false);
            }

            if (failed)
            {
                Write(prefix + " code=9001", true);
                throw new InteropException(InjectedFaultCode, "Injected fault at " + point + ".");
            }
        }

        /// <summary>The mode token of the last valid entry of the point, or null.</summary>
        public static string ActiveMode(string point)
        {
            string action = FindAction(point);
            return action == null ? null : ModeOf(action);
        }

        /// <summary>True while a timeout or hang is active at the point.</summary>
        public static bool StateCheckTimesOut(string point)
        {
            string mode = ActiveMode(point);
            return mode == "timeout" || mode == "hang";
        }

        /// <summary>Drops the barriers, so that the next repeat starts clean.</summary>
        public static void ResetBarriers()
        {
            lock (BarrierGate)
            {
                foreach (BarrierState state in Barriers.Values)
                {
                    state.Dispose();
                }

                Barriers.Clear();
            }
        }

        // The last valid entry of the point wins.
        private static string FindAction(string point)
        {
            string setting = Environment.GetEnvironmentVariable("WSA_FAULTS");
            if (setting == null)
            {
                return null;
            }

            ReportIgnored(setting);
            if (!Names.Contains(point, StringComparer.Ordinal))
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
                if (IsValid(point, action))
                {
                    found = action;
                }
            }

            return found;
        }

        // One warning per ignored entry for each setting and log sink; Reach still ignores the entry.
        private static void ReportIgnored(string setting)
        {
            lock (ReportGate)
            {
                if (!string.Equals(_reportedSetting, setting, StringComparison.Ordinal))
                {
                    _reportedSetting = setting;
                    Reported.Clear();
                }

                foreach (string part in setting.Split(','))
                {
                    string entry = part.Trim();
                    if (entry.Length == 0 || !Reported.Add(entry))
                    {
                        continue;
                    }

                    string reason = IgnoredReason(entry);
                    if (reason != null)
                    {
                        Write("fault entry '" + entry + "' ignored: " + reason, true);
                    }
                }
            }
        }

        // Null when the entry is valid or belongs to the startup parser of Workshop.Contracts.Interop.
        private static string IgnoredReason(string entry)
        {
            int colon = entry.IndexOf(':');
            if (colon < 0)
            {
                return "malformed, expected <point>:<action>";
            }

            string point = entry.Substring(0, colon);
            if (Workshop.Contracts.Interop.FaultPoints.IsStartupPoint(point))
            {
                return null;
            }

            if (!Names.Contains(point, StringComparer.Ordinal))
            {
                return "unknown point '" + point + "'";
            }

            string action = entry.Substring(colon + 1);
            if (IsValid(point, action))
            {
                return null;
            }

            string mode = ModeOf(action);
            string allowed = "; allowed at " + point + ": " + string.Join(", ", ModesAt(point).Select(FormOf));
            if (!IsKnownMode(mode))
            {
                return "unknown mode '" + mode + "'" + allowed;
            }

            if (!ModesAt(point).Contains(mode))
            {
                return "mode '" + mode + "' is not allowed at " + point + allowed;
            }

            return "invalid value '" + action + "' for mode '" + mode + "'" + allowed;
        }

        private static IList<string> ModesAt(string point)
        {
            var modes = new List<string> { FailAction, "delay", "block" };
            if (point == AfterCreatePoint)
            {
                modes.AddRange(AfterCreateModes);
            }
            else if (point == MigratePoint)
            {
                modes.AddRange(StepModes);
            }
            else if (point == ValidatePoint)
            {
                modes.AddRange(StepModes);
                modes.AddRange(ValidateConsumerModes);
            }
            else if (point == BarrierPoint)
            {
                modes.Add("barrier");
            }
            else if (point == RefusalPoint)
            {
                modes.Add("refuse");
            }

            return modes;
        }

        private static bool IsKnownMode(string mode)
        {
            return mode == FailAction || mode == "delay" || mode == "block" || mode == "barrier" || mode == "refuse"
                || Array.IndexOf(AfterCreateModes, mode) >= 0
                || Array.IndexOf(StepModes, mode) >= 0
                || Array.IndexOf(ValidateConsumerModes, mode) >= 0;
        }

        private static string FormOf(string mode)
        {
            switch (mode)
            {
                case "delay":
                    return "delay:<ms>";
                case "block":
                    return "block:<event>";
                case "barrier":
                    return "barrier:<2 to 16>";
                case "refuse":
                    return "refuse:target=<ready|failed|all>:phase=<before_create|after_create>";
                default:
                    return mode;
            }
        }

        private static string ModeOf(string action)
        {
            int colon = action.IndexOf(':');
            return colon < 0 ? action : action.Substring(0, colon);
        }

        private static bool IsValid(string point, string action)
        {
            int milliseconds;
            string mode = ModeOf(action);
            bool bare = mode.Length == action.Length;
            switch (mode)
            {
                case FailAction:
                    return bare;
                case "delay":
                    return TryParseDelay(action, out milliseconds);
                case "block":
                    return action.Length > BlockPrefix.Length;
                case "hold":
                case "drop_connection":
                case "timeout":
                case "hang":
                    return bare && (point == AfterCreatePoint || point == MigratePoint || point == ValidatePoint);
                case "fail_and_hold":
                case "alter_creator":
                    return bare && point == AfterCreatePoint;
                case "schema_version":
                case "missing_mapping":
                case "identity_mismatch":
                    return bare && point == ValidatePoint;
                case "barrier":
                    return point == BarrierPoint && ParseParties(action) > 0;
                case "refuse":
                    return point == RefusalPoint && CatalogRefusal.Parse(action) != null;
                default:
                    return false;
            }
        }

        // 0 when the party count is missing, not digits, or outside 2 to 16.
        private static int ParseParties(string action)
        {
            string[] parts = action.Split(':');
            int parties;
            if (parts.Length == 2
                && int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out parties)
                && parties >= MinimumParties
                && parties <= MaximumParties)
            {
                return parties;
            }

            return 0;
        }

        // True when the effect ran.
        private static bool ApplyEffect(string point, string mode, FaultContext context)
        {
            IFaultEffects effects = Effects;
            if (effects == null)
            {
                Write("fault " + point + " needs an IFaultEffects for " + mode + " and none is registered", true);
                return false;
            }

            if (mode == "drop_connection")
            {
                effects.DropConnection(context);
            }
            else if (mode == "alter_creator")
            {
                effects.AlterCreator(context);
            }
            else
            {
                effects.Hold(context);
            }

            return true;
        }

        // False when there is no token to wait on; the caller then fails with 9001 after 30 s.
        private static bool Hang(FaultContext context, string point, string prefix)
        {
            CancellationToken token = context == null ? CancellationToken.None : context.Cancellation;
            if (!token.CanBeCanceled)
            {
                Thread.Sleep(BlockMilliseconds);
                return false;
            }

            token.WaitHandle.WaitOne();
            Write(prefix + " timeout", true);
            throw new FaultTimeoutException("Injected hang ended at " + point + ".");
        }

        // False when the other parties do not arrive in time or the barriers are reset.
        private static bool WaitAtBarrier(string point, int parties)
        {
            BarrierState state;
            lock (BarrierGate)
            {
                if (!Barriers.TryGetValue(point, out state) || state.Parties != parties)
                {
                    if (state != null)
                    {
                        state.Dispose();
                    }

                    state = new BarrierState(parties);
                    Barriers[point] = state;
                }
            }

            try
            {
                return state.Barrier.SignalAndWait(BlockMilliseconds, state.Cancellation.Token);
            }
            catch (Exception e) when (e is OperationCanceledException || e is ObjectDisposedException || e is InvalidOperationException)
            {
                return false;
            }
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

        internal static void Write(string text, bool warning)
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

        private sealed class BarrierState
        {
            public BarrierState(int parties)
            {
                Parties = parties;
                Barrier = new Barrier(parties);
            }

            public int Parties { get; }

            public Barrier Barrier { get; }

            public CancellationTokenSource Cancellation { get; } = new CancellationTokenSource();

            public void Dispose()
            {
                Cancellation.Cancel();
                Barrier.Dispose();
            }
        }
    }
}
#endif
