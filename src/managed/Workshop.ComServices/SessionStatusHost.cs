using System;
using System.Globalization;
using System.Runtime.InteropServices;
using Workshop.Contracts.Interop;

namespace Workshop.ComServices
{
    /// <summary>Registers and revokes the class object of the session-status service.</summary>
    public static class SessionStatusHost
    {
        private static readonly SessionStatusCounters Counters = new SessionStatusCounters();
        private static ISessionStatusProvider _source;
        private static Action<int> _revoke;
        private static int? _cookie;

        internal static ISessionStatusProvider Source
        {
            get { return _source ?? (_source = new SessionStatusProvider()); }
            set { _source = value; }
        }

        internal static IInteropLog Log { get; private set; }

        /// <summary>Stores the log and, when asked, registers the class object on the calling STA thread.</summary>
        public static void Start(IInteropLog log, bool registerService)
        {
            Start(log, registerService, Register);
        }

        internal static void Start(IInteropLog log, bool registerService, Func<int> register, Action<int> revoke = null)
        {
            Log = log;
            if (!registerService)
            {
                log?.Warn("com not registered: --no-com-register");
                return;
            }

            log?.Info("[trace] COM1 SessionStatusHost.Start");
            try
            {
                _cookie = register();
                _revoke = revoke ?? Revoke;
                log?.Info("com registered clsid=" + typeof(SessionStatusService).GUID.ToString("B")
                    + " context=InProcessServer flags=MultipleUse");
            }
            catch (Exception e)
            {
                // Startup continues without the service; the status command then reports it as not available.
                log?.Error(string.Format(CultureInfo.InvariantCulture, "com registration failed hr=0x{0:X8}", e.HResult));
            }
        }

        /// <summary>
        /// Revokes the class object, writes the exit line and drops the references of the host.
        /// Returns false when a caller still holds an instance or the revocation fails.
        /// </summary>
        public static bool Stop()
        {
            bool clean = true;
            if (!_cookie.HasValue)
            {
                Log?.Info("com exit instances=0 the service was not registered");
            }
            else
            {
                int failure = 0;
                Log?.Info("[trace] COM4 SessionStatusHost.Stop");
                try
                {
                    _revoke(_cookie.Value);
                }
                catch (Exception e)
                {
                    failure = e.HResult;
                }

                int instances = Counters.Instances;
                string line = "com exit instances=" + instances.ToString(CultureInfo.InvariantCulture);
                clean = failure == 0 && instances == 0;
                if (failure != 0)
                {
                    Log?.Error(string.Format(CultureInfo.InvariantCulture, "{0} revoked=false hr=0x{1:X8}", line, failure));
                }
                else if (instances != 0)
                {
                    Log?.Warn(line + " revoked=true");
                }
                else
                {
                    Log?.Info(line + " revoked=true");
                }
            }

            _cookie = null;
            _revoke = null;
            _source = null;
            Counters.Clear();
            return clean;
        }

        /// <summary>Writes the instance counters to the log.</summary>
        public static void DumpCounters()
        {
            Counters.Write(Log);
        }

        internal static void Add(SessionStatusService instance)
        {
            Counters.Add(instance);
        }

#if DEBUG
        /// <summary>Switches between the self-test probe source and the shipped source.</summary>
        public static void UseProbeSource(bool probe)
        {
            // Null makes the next read of Source create the shipped one.
            Source = probe ? new SelfTestProbeSource() : null;
        }
#endif

        private static int Register()
        {
            return new RegistrationServices().RegisterTypeForComClients(
                typeof(SessionStatusService),
                RegistrationClassContext.InProcessServer,
                RegistrationConnectionType.MultipleUse);
        }

        private static void Revoke(int cookie)
        {
            new RegistrationServices().UnregisterTypeForComClients(cookie);
        }
    }
}
