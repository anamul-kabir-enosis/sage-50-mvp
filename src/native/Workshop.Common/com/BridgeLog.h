#pragma once

#include <windows.h>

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

}
}
