#include "pch.h"
#include "ShellCallbacks.h"
#include "NativeCallbacks.h"
#include "ShellNotifier.h"
#include <stdexcept>
#include "interop/ErrorGuard.h"

namespace
{

typedef long (__cdecl* BridgeLogFn)(int, const wchar_t*);
typedef long (__cdecl* BridgeRegisterFn)(const WsNativeCallbacks*);
typedef long (__cdecl* BridgeOpenViewFn)(const WsViewRequest*, WsResult*);
typedef long (__cdecl* BridgeCloseAllFn)(WsResult*);
typedef long (__cdecl* BridgePreTranslateFn)(const MSG*, int*, WsResult*);
typedef long (__cdecl* BridgeRunDiagnosticFn)(int, WsResult*);
typedef long (__cdecl* BridgeDeliverFn)(const WsResult*, WsResult*);

const wchar_t* const kHelloCallbackText = L"Native callback received from the Hello form.";

HMODULE BridgeModule()
{
    return ::GetModuleHandleW(L"Workshop.Bridge.dll");
}

template <class Fn>
Fn BridgeProc(const char* name)
{
    HMODULE bridge = BridgeModule();
    return bridge != nullptr ? reinterpret_cast<Fn>(::GetProcAddress(bridge, name)) : nullptr;
}

void SetResult(WsResult* out, long code, const wchar_t* message)
{
    out->structSize = sizeof(WsResult);
    out->code = code;
    wcsncpy_s(out->message, message != nullptr ? message : L"", _TRUNCATE);
}

bool g_reportingError = false;

void LogEscape(const std::wstring& detail)
{
    if (!detail.empty())
    {
        wsa::shell::LogLine(2, (L"native exception: " + detail).c_str());
    }
}

HWND MainFrameCallback(void*)
{
    CWnd* frame = AfxGetApp() != nullptr ? AfxGetApp()->m_pMainWnd : nullptr;
    return frame != nullptr ? frame->GetSafeHwnd() : nullptr;
}

void LogCallback(void*, int level, const wchar_t* text)
{
    WsResult guarded = {};
    std::wstring detail;
    wsa::interop::GuardCall([level, text] { wsa::shell::LogLine(level, text); }, &guarded, &detail);
}

HWND GuardedMainFrame(void* ctx)
{
    HWND frame = nullptr;
    WsResult guarded = {};
    std::wstring detail;
    wsa::interop::GuardCall([ctx, &frame] { frame = MainFrameCallback(ctx); }, &guarded, &detail);
    LogEscape(detail);
    return frame;
}

void ReportErrorCallback(void*, const WsResult* error)
{
    WsResult guarded = {};
    std::wstring detail;
    wsa::interop::GuardCall([error]
    {
        if (error != nullptr)
        {
            wsa::shell::ReportError(error->code, error->message);
        }
    }, &guarded, &detail);
    LogEscape(detail);
}

void RunTaskBody(const WsTaskRequest* req, WsResult* out)
{
    SetResult(out, 0, L"");
    wsa::shell::LogLine(0, L"[trace] CP10 RunTask");
    if (req == nullptr || req->structSize < sizeof(WsTaskRequest))
    {
        SetResult(out, wsa::interop::kUnexpected, wsa::interop::UnexpectedMessage());
        return;
    }
    if (req->taskId == WsTask_ShowMessage)
    {
        if (req->silent != 0)
        {
            wsa::shell::LogLine(0, L"native callback received (silent)");
            return;
        }
        wsa::shell::MessageBoxNotifier notifier;
        notifier.ShowInfo(GuardedMainFrame(nullptr), kHelloCallbackText);
        wsa::shell::LogLine(0, L"native callback received");
        return;
    }
#ifdef _DEBUG
    if (req->taskId == WsTask_DiagThrowNative)
    {
        throw std::runtime_error("Injected native exception");
    }
#endif
    SetResult(out, wsa::interop::kUnexpected, wsa::interop::UnexpectedMessage());
}

void RunTaskCallback(void*, const WsTaskRequest* req, WsResult* out)
{
    std::wstring detail;
    wsa::interop::GuardCall([req, out] { RunTaskBody(req, out); }, out, &detail);
    LogEscape(detail);
}

}

namespace wsa
{
namespace shell
{

void LogLine(int level, const wchar_t* text)
{
    BridgeLogFn log = BridgeProc<BridgeLogFn>("WsBridge_Log");
    if (log != nullptr && log(level, text) == 0)
    {
        return;
    }
    ::OutputDebugStringW(text);
    ::OutputDebugStringW(L"\n");
}

void RegisterNativeCallbacks()
{
    BridgeRegisterFn reg = BridgeProc<BridgeRegisterFn>("WsBridge_RegisterNativeCallbacks");
    if (reg == nullptr)
    {
        return;
    }
    WsNativeCallbacks table = {};
    table.structSize = sizeof(WsNativeCallbacks);
    table.RunTask = &RunTaskCallback;
    table.GetMainFrame = &GuardedMainFrame;
    table.ReportError = &ReportErrorCallback;
    table.Log = &LogCallback;
    reg(&table);
}

bool OpenView(int viewId, WsResult* out)
{
    BridgeOpenViewFn open = BridgeProc<BridgeOpenViewFn>("WsBridge_OpenView");
    if (open == nullptr)
    {
        return false;
    }
    WsViewRequest request = {};
    request.structSize = sizeof(WsViewRequest);
    request.viewId = viewId;
    long hr = open(&request, out);
    if (hr != 0)
    {
        SetResult(out, hr, L"The view call failed.");
    }
    return true;
}

void CloseAllViews()
{
    BridgeCloseAllFn close = BridgeProc<BridgeCloseAllFn>("WsBridge_CloseAllViews");
    if (close != nullptr)
    {
        WsResult result = {};
        close(&result);
    }
}

bool PreTranslate(const MSG* msg)
{
    BridgePreTranslateFn translate = BridgeProc<BridgePreTranslateFn>("WsBridge_PreTranslateMessage");
    if (translate == nullptr)
    {
        return false;
    }
    int handled = 0;
    WsResult result = {};
    return translate(msg, &handled, &result) == 0 && handled != 0;
}

bool RunDiagnostic(int which, WsResult* out)
{
    BridgeRunDiagnosticFn run = BridgeProc<BridgeRunDiagnosticFn>("WsBridge_RunDiagnostic");
    if (run == nullptr)
    {
        return false;
    }
    long hr = run(which, out);
    if (hr != 0)
    {
        SetResult(out, hr, L"The diagnostic call failed.");
    }
    return true;
}

bool DeliverNativeResult(const WsResult* result, WsResult* out)
{
    BridgeDeliverFn deliver = BridgeProc<BridgeDeliverFn>("WsBridge_DeliverNativeResult");
    if (deliver == nullptr)
    {
        return false;
    }
    long hr = deliver(result, out);
    if (hr != 0)
    {
        SetResult(out, hr, L"The deliver call failed.");
    }
    return true;
}

void ReportError(long code, const wchar_t* message)
{
    std::wstring line = L"error code=" + std::to_wstring(code) + L" message=" + (message != nullptr ? message : L"");
    if (g_reportingError)
    {
        LogLine(2, (line + L" (nested report, no box)").c_str());
        return;
    }
    g_reportingError = true;
    MessageBoxNotifier notifier;
    notifier.ShowError(MainFrameCallback(nullptr), code, message);
    g_reportingError = false;
    LogLine(2, line.c_str());
}

}
}
