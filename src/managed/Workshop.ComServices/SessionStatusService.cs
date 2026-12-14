using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using Workshop.Contracts.Interop;

namespace Workshop.ComServices
{
    /// <summary>COM class of the session-status service.</summary>
    [ComVisible(true)]
    [Guid("80637872-10A1-4E96-97C4-40B6B91BCB8D")]
    [ClassInterface(ClassInterfaceType.None)]
    public sealed class SessionStatusService : IWorkshopSessionStatus
    {
        private readonly ISessionStatusProvider _source;
        private readonly IInteropLog _log;

        /// <summary>Used by COM activation; takes the source and log of the host.</summary>
        public SessionStatusService()
            : this(SessionStatusHost.Source, SessionStatusHost.Log)
        {
        }

        internal SessionStatusService(ISessionStatusProvider source, IInteropLog log)
        {
            _source = source;
            _log = log;
            SessionStatusHost.Add(this);
        }

        /// <summary>Returns the session state.</summary>
        public void GetState(out int state)
        {
            _log?.Info("[trace] COM3 SessionStatusService.GetState");
            state = (int)_source.State;
        }

        /// <summary>Returns the code and name of the company of the session.</summary>
        public void GetActiveCompany(out string code, out string displayName)
        {
            ActiveCompany company = _source.ActiveCompany;
            code = company?.Code ?? string.Empty;
            displayName = company?.DisplayName ?? string.Empty;
        }

        /// <summary>Returns the session token.</summary>
        public void GetSessionId(out string token)
        {
            token = _source.SessionId ?? string.Empty;
        }

        /// <summary>Returns the company codes.</summary>
        public void ListCompanies(out string[] codes)
        {
            IReadOnlyList<string> companies = _source.Companies;
            if (companies == null)
            {
                // Crosses COM as E_NOTIMPL.
                throw new NotImplementedException();
            }

            codes = companies.ToArray();
        }
    }
}
