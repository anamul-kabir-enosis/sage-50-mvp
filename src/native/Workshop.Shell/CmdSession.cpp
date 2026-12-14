#if defined(_DEBUG) && defined(_AFXDLL)
// The MFC headers must precede every header that includes windows.h.
#include <afxwin.h>
#include <afxext.h>
#include "MainFrm.h"
#endif

#include "CommandHandlers.h"
#include "com/BridgeLog.h"
#include "com/SessionStatusCommand.h"
#include "com/SessionStatusText.h"
#include "ids_shell.h"

#include <atlbase.h>
#include <cwchar>

namespace
{

HRESULT ActivateInProcess(IWorkshopSessionStatus** status)
{
    return ::CoCreateInstance(__uuidof(WorkshopSessionStatus), nullptr, CLSCTX_INPROC_SERVER,
        __uuidof(IWorkshopSessionStatus), reinterpret_cast<void**>(status));
}

}

namespace CmdSession
{

void OnSessionStatus(wsa::shell::IUserNotifier& notifier, ActivateSessionStatus activate)
{
    wsa::com::BridgeLog(0, L"[trace] COM2 CmdSession::OnSessionStatus");
    CComPtr<IWorkshopSessionStatus> status;
    HRESULT hr = activate(&status);
    if (FAILED(hr))
    {
        wsa::com::BridgeLogFailure(L"com activation failed", hr);
        wchar_t text[192] = {};
        swprintf_s(text, L"The session-status service is not available (error 0x%08lX).%ls",
            static_cast<unsigned long>(hr),
            hr == REGDB_E_CLASSNOTREG ? L"\nRestart the application with the service registered." : L"");
        notifier.Show(text);
        return;
    }

    long state = 0;
    CComBSTR code;
    CComBSTR displayName;
    CComBSTR token;
    hr = status->GetState(&state);
    if (SUCCEEDED(hr))
    {
        hr = status->GetActiveCompany(&code, &displayName);
    }
    if (SUCCEEDED(hr))
    {
        hr = status->GetSessionId(&token);
    }

    if (FAILED(hr))
    {
        wsa::com::BridgeLogFailure(L"com session status call failed", hr);
    }
    notifier.Show(FAILED(hr)
        ? SessionStatusText::ReadError(hr).c_str()
        : SessionStatusText::Status(state, code, displayName, token).c_str());
}

void DumpCounters()
{
    // Resolved by name, so that neither the shell nor its tests link the CLR.
    typedef long (__cdecl* DumpFn)();
    const HMODULE bridge = ::GetModuleHandleW(L"Workshop.Bridge.dll");
    const DumpFn dump = bridge != nullptr
        ? reinterpret_cast<DumpFn>(::GetProcAddress(bridge, "WsBridge_DumpSessionCounters")) : nullptr;
    if (dump == nullptr || dump() != 0)
    {
        wsa::com::BridgeLog(1, L"com counters unavailable");
    }
}

}

#if defined(_DEBUG) && defined(_AFXDLL)
void MainFrame::OnDiagSessionCounters()
{
    CmdSession::DumpCounters();
}
#endif

namespace wsa
{
namespace shell
{
namespace cmd
{

void CompanySessionStatus(IUserNotifier& notifier)
{
    CmdSession::OnSessionStatus(notifier, &ActivateInProcess);
}

const StubCommand* StubCommandTable(std::size_t* count)
{
    static const StubCommand kTable[] = {
        { ID_COMPANY_CREATE, &CompanyCreate },
        { ID_COMPANY_OPEN, &CompanyOpen },
        { ID_COMPANY_CLOSE, &CompanyClose },
        { ID_COMPANY_SWITCH, &CompanySwitch },
        { ID_COMPANY_SESSION_STATUS, &CompanySessionStatus },
        { ID_MAINTAIN_CUSTOMERS, &MaintainCustomers },
        { ID_MAINTAIN_VENDORS, &MaintainVendors },
        { ID_MAINTAIN_STOCK_ITEMS, &MaintainStockItems },
        { ID_TASKS_NEW_SALES_INVOICE, &TasksNewSalesInvoice },
        { ID_LISTS_SALES_INVOICES, &ListsSalesInvoices },
    };
    *count = sizeof(kTable) / sizeof(kTable[0]);
    return kTable;
}

}
}
}
