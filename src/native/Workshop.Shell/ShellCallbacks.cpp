#include "pch.h"
#include "ShellCallbacks.h"
#include "NativeCallbacks.h"

namespace
{

typedef long (__cdecl* BridgeLogFn)(int, const wchar_t*);
typedef long (__cdecl* BridgeRegisterFn)(const WsNativeCallbacks*);

HMODULE BridgeModule()
{
    return ::GetModuleHandleW(L"Workshop.Bridge.dll");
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

}

namespace wsa
{
namespace shell
{

void LogLine(int level, const wchar_t* text)
{
    HMODULE bridge = BridgeModule();
    BridgeLogFn log = bridge != nullptr ? reinterpret_cast<BridgeLogFn>(::GetProcAddress(bridge, "WsBridge_Log")) : nullptr;
    if (log != nullptr && log(level, text) == 0)
    {
        return;
    }
    ::OutputDebugStringW(text);
    ::OutputDebugStringW(L"\n");
}

void RegisterNativeCallbacks()
{
    HMODULE bridge = BridgeModule();
    BridgeRegisterFn reg = bridge != nullptr ? reinterpret_cast<BridgeRegisterFn>(::GetProcAddress(bridge, "WsBridge_RegisterNativeCallbacks")) : nullptr;
    if (reg == nullptr)
    {
        return;
    }
    WsNativeCallbacks table = {};
    table.structSize = sizeof(WsNativeCallbacks);
    table.GetMainFrame = &MainFrameCallback;
    table.Log = &LogCallback;
    reg(&table);
}

}
}
