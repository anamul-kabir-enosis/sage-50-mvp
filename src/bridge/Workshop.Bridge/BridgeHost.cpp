#include "pch.h"
#include "BridgeExports.h"

// Kept unmanaged so the export is a plain native entry point, not an IJW thunk.
#pragma managed(push, off)
extern "C" long WsBridge_GetVersion(unsigned* version)
{
    if (version == nullptr)
    {
        return static_cast<long>(E_POINTER);
    }
    *version = 1;
    return 0;
}

namespace
{

struct ShellRunArgs
{
    unsigned structSize;
    unsigned flags;
};

typedef long (__cdecl* ShellRunFn)(const ShellRunArgs*);

// Runs on the caller's STA thread; the shell owns the message loop until it returns.
long RunShellOnCallerThread(int* exitCode)
{
    HMODULE self = nullptr;
    if (!::GetModuleHandleExW(GET_MODULE_HANDLE_EX_FLAG_FROM_ADDRESS | GET_MODULE_HANDLE_EX_FLAG_UNCHANGED_REFCOUNT,
            reinterpret_cast<LPCWSTR>(&WsBridge_GetVersion), &self))
    {
        return static_cast<long>(HRESULT_FROM_WIN32(::GetLastError()));
    }
    wchar_t path[MAX_PATH] = {};
    DWORD n = ::GetModuleFileNameW(self, path, MAX_PATH);
    if (n == 0 || n >= MAX_PATH)
    {
        return static_cast<long>(E_FAIL);
    }
    wchar_t* slash = wcsrchr(path, L'\\');
    if (slash == nullptr || (slash + 1 - path) + wcslen(L"Workshop.Shell.dll") >= MAX_PATH)
    {
        return static_cast<long>(E_FAIL);
    }
    wcscpy_s(slash + 1, MAX_PATH - (slash + 1 - path), L"Workshop.Shell.dll");

    HMODULE shell = ::LoadLibraryW(path);
    if (shell == nullptr)
    {
        return static_cast<long>(HRESULT_FROM_WIN32(::GetLastError()));
    }
    ShellRunFn run = reinterpret_cast<ShellRunFn>(::GetProcAddress(shell, "WsShell_Run"));
    if (run == nullptr)
    {
        return static_cast<long>(HRESULT_FROM_WIN32(::GetLastError()));
    }
    ShellRunArgs args = { sizeof(ShellRunArgs), 0 };
    long hr = run(&args);
    *exitCode = (hr == 0) ? 0 : 1;
    return hr;
}

}
#pragma managed(pop)

namespace Workshop
{
namespace Bridge
{

public ref class BridgeHost abstract sealed
{
public:
    static int Run(cli::array<System::String^>^ args)
    {
        (void)args;
        int exitCode = 1;
        long hr = RunShellOnCallerThread(&exitCode);
        return hr == 0 ? exitCode : 1;
    }
};

}
}
