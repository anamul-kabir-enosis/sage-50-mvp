using System.Runtime.InteropServices;

namespace Workshop.ComServices
{
    /// <summary>Managed declaration of the interface in WorkshopSession.idl, in the same method order.</summary>
    [ComVisible(true)]
    [Guid("5A2EF551-AA01-4CCF-BEB4-A2A2A3F9EEC9")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IWorkshopSessionStatus
    {
        /// <summary>Returns the session state.</summary>
        void GetState(out int state);

        /// <summary>Returns the code and name of the company of the session.</summary>
        void GetActiveCompany(
            [MarshalAs(UnmanagedType.BStr)] out string code,
            [MarshalAs(UnmanagedType.BStr)] out string displayName);

        /// <summary>Returns the session token.</summary>
        void GetSessionId([MarshalAs(UnmanagedType.BStr)] out string token);

        /// <summary>Returns the company codes.</summary>
        void ListCompanies(
            [MarshalAs(UnmanagedType.SafeArray, SafeArraySubType = VarEnum.VT_BSTR)] out string[] codes);
    }
}
