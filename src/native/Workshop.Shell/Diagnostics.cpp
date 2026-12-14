#include "pch.h"
#include "MainFrm.h"

#ifdef _DEBUG

#include "NativeCallbacks.h"
#include "ShellCallbacks.h"
#include "ShellApi.h"
#include "interop/ResultTranslation.h"
#include "testhooks/FaultPoints.h"

namespace
{

constexpr DWORD kWatchdogMilliseconds = 4000;
constexpr UINT kSelfTestFailureExitCode = 12;

HANDLE g_selfTestDone = nullptr;

DWORD WINAPI WatchdogThread(LPVOID)
{
    if (::WaitForSingleObject(g_selfTestDone, kWatchdogMilliseconds) == WAIT_TIMEOUT)
    {
        wsa::shell::LogLine(2, L"selftest round-trip failed: watchdog timeout");
        ::ExitProcess(kSelfTestFailureExitCode);
    }
    return 0;
}

#ifdef WSA_TEST_HOOKS
// Both sides reach the point, also when the native one has already failed.
bool IsSelfTestFaultInjected()
{
    const long nativeCode = WSA_FAULT_POINT("diag.selftest");
    WsResult managed = {};
    const bool reached = wsa::shell::RunDiagnostic(3, &managed);
    return nativeCode != 0 || (reached && managed.code != 0);
}
#endif

}

void MainFrame::OnDiagHello()
{
    wsa::shell::LogLine(0, L"[trace] CP05 MainFrame::OnDiagHello");
    WsResult result = {};
    if (!wsa::shell::OpenView(WsView_Hello, &result))
    {
        wsa::shell::ReportError(wsa::interop::kUnexpected, L"The managed views are not available.");
        return;
    }
    if (result.code != 0)
    {
        wsa::shell::ReportError(result.code, result.message);
    }
}

void MainFrame::OnDiagInjectError()
{
    WsResult injected = {};
    wsa::interop::MakeResult(&injected, 1001, L"Injected native failure");
    WsResult result = {};
    if (!wsa::shell::DeliverNativeResult(&injected, &result))
    {
        wsa::shell::ReportError(wsa::interop::kUnexpected, L"The managed views are not available.");
        return;
    }
    wsa::shell::ReportError(injected.code, injected.message);
}

void MainFrame::OnDiagInjectNativeException()
{
    WsResult result = {};
    if (!wsa::shell::RunDiagnostic(1, &result))
    {
        wsa::shell::ReportError(wsa::interop::kUnexpected, L"The managed views are not available.");
        return;
    }
    if (result.code != 0)
    {
        wsa::shell::ReportError(result.code, result.message);
    }
}

void MainFrame::OnDiagSelfTest()
{
    wsa::shell::LogLine(0, L"selftest started");
    g_selfTestDone = ::CreateEventW(nullptr, TRUE, FALSE, nullptr);
    HANDLE watchdog = ::CreateThread(nullptr, 0, &WatchdogThread, nullptr, 0, nullptr);
    if (watchdog != nullptr)
    {
        ::CloseHandle(watchdog);
    }

#ifdef WSA_TEST_HOOKS
    if (IsSelfTestFaultInjected())
    {
        wsa::shell::LogLine(2, L"selftest round-trip failed: injected fault");
        ::ExitProcess(kSelfTestFailureExitCode);
    }
#endif

    WsResult result = {};
    bool ok = wsa::shell::OpenView(WsView_Hello, &result) && result.code == 0;
    if (ok)
    {
        result = {};
        ok = wsa::shell::RunDiagnostic(2, &result) && result.code == 0;
    }
    if (!ok)
    {
        wsa::shell::LogLine(2, L"selftest round-trip failed");
        ::ExitProcess(kSelfTestFailureExitCode);
    }
    ::SetEvent(g_selfTestDone);
    wsa::shell::LogLine(0, L"selftest round-trip passed");
    PostMessage(WM_CLOSE);
}

#endif
