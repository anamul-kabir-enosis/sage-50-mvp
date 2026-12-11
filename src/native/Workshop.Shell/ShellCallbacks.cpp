#include "pch.h"
#include "ShellCallbacks.h"
#include "NativeCallbacks.h"
#include "ShellNotifier.h"

namespace
{

typedef long (__cdecl* BridgeLogFn)(int, const wchar_t*);
typedef long (__cdecl* BridgeRegisterFn)(const WsNativeCallbacks*);
typedef long (__cdecl* BridgeOpenViewFn)(const WsViewRequest*, WsResult*);
typedef long (__cdecl* BridgeCloseAllFn)(WsResult*);
typedef long (__cdecl* BridgePreTranslateFn)(const MSG*, int*, WsResult*);
typedef long (__cdecl* BridgeRunDiagnosticFn)(int, WsResult*);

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

void LogCallback(void*, int level, const wchar_t* text)
{
    wsa::shell::LogLine(level, text);
}

HWND MainFrameCallback(void*)
{
    CWnd* frame = AfxGetApp() != nullptr ? AfxGetApp()->m_pMainWnd : nullptr;
    return frame != nullptr ? frame->GetSafeHwnd() : nullptr;
}

void RunTaskCallback(void*, const WsTaskRequest* req, WsResult* out)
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
        notifier.ShowInfo(MainFrameCallback(nullptr), kHelloCallbackText);
        wsa::shell::LogLine(0, L"native callback received");
        return;
    }
    SetResult(out, wsa::interop::kUnexpected, wsa::interop::UnexpectedMessage());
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
    table.GetMainFrame = &MainFrameCallback;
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

void ReportError(long code, const wchar_t* message)
{
    MessageBoxNotifier notifier;
    notifier.ShowError(MainFrameCallback(nullptr), code, message);
    std::wstring line = L"error code=" + std::to_wstring(code) + L" message=" + (message != nullptr ? message : L"");
    LogLine(2, line.c_str());
}

}
}
