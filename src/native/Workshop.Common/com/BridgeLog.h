#pragma once

#include <windows.h>
#include <cwchar>

namespace wsa
{
namespace com
{

// Writes one line to the launcher log when the bridge is loaded, else to the debugger output.
inline void BridgeLog(int level, const wchar_t* text) // 0 info, 1 warn, 2 error
{
    typedef long (__cdecl* LogFn)(int, const wchar_t*);
    const HMODULE bridge = ::GetModuleHandleW(L"Workshop.Bridge.dll");
    const LogFn log = bridge != nullptr ? reinterpret_cast<LogFn>(::GetProcAddress(bridge, "WsBridge_Log")) : nullptr;
    if (log != nullptr && log(level, text) == 0)
    {
        return;
    }
    ::OutputDebugStringW(text);
    ::OutputDebugStringW(L"\n");
}

// Writes a warning line with the HRESULT of the failed operation.
inline void BridgeLogFailure(const wchar_t* what, HRESULT hr)
{
    wchar_t line[96] = {};
    swprintf_s(line, L"%ls hr=0x%08lX", what, static_cast<unsigned long>(hr));
    BridgeLog(1, line);
}

}
}
