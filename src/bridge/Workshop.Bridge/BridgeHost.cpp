#include "pch.h"
#include "BridgeExports.h"
#include "NativeCallbacks.h"
#include "ManagedViews.h"
#include <msclr/marshal_cppstd.h>
#include <vcclr.h>
#include "interop/ResultTranslation.h"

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
    const WsStartInfo* startInfo;
};

typedef long (__cdecl* ShellRunFn)(const ShellRunArgs*);

// Runs on the caller's STA thread; the shell owns the message loop until it returns.
// Returns 0 when the shell ran (exitCode holds its code), otherwise the load failure.
long RunShellOnCallerThread(const WsStartInfo* startInfo, int* exitCode)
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
    ShellRunArgs args = { sizeof(ShellRunArgs), 0, startInfo };
    *exitCode = static_cast<int>(run(&args));
    return 0;
}

}
#pragma managed(pop)

namespace Workshop
{
namespace Bridge
{

using namespace System;
using namespace Workshop::Contracts::Interop;

public ref class BridgeHost abstract sealed
{
public:
    static int Run(StartInfo^ startInfo, IViewFactory^ viewFactory, IInteropLog^ log, IDiagnostics^ diagnostics)
    {
        s_log = log;
        LogLine(0, "[trace] CP02 BridgeHost::Run");

        WsStartInfo native = {};
        native.structSize = sizeof(WsStartInfo);
        if (startInfo != nullptr)
        {
            if (startInfo->SelfTest)
            {
                native.flags |= 1u;
            }
#ifdef WSA_TEST_HOOKS
            if (startInfo->Faults != nullptr && startInfo->Faults->Has("shell.start_failure"))
            {
                native.flags |= 2u;
            }
#endif
            if (startInfo->ReservedCompanyCode != nullptr)
            {
                std::wstring company = msclr::interop::marshal_as<std::wstring>(startInfo->ReservedCompanyCode);
                wcsncpy_s(native.reservedCompany, company.c_str(), _TRUNCATE);
            }
        }

        WsBridge_SetSelfTest(startInfo != nullptr && startInfo->SelfTest);
        System::Runtime::InteropServices::GCHandle factoryHandle;
        System::Runtime::InteropServices::GCHandle diagnosticsHandle;
        if (viewFactory != nullptr)
        {
            factoryHandle = System::Runtime::InteropServices::GCHandle::Alloc(viewFactory);
        }
        if (diagnostics != nullptr)
        {
            diagnosticsHandle = System::Runtime::InteropServices::GCHandle::Alloc(diagnostics);
        }
        WsBridge_ConfigureViews(
            viewFactory != nullptr ? System::Runtime::InteropServices::GCHandle::ToIntPtr(factoryHandle).ToPointer() : nullptr,
            diagnostics != nullptr ? System::Runtime::InteropServices::GCHandle::ToIntPtr(diagnosticsHandle).ToPointer() : nullptr);

        int exitCode = ExitCodes::ShellLoadFailure;
        long hr = RunShellOnCallerThread(&native, &exitCode);
        WsBridge_ConfigureViews(nullptr, nullptr);
        if (factoryHandle.IsAllocated)
        {
            factoryHandle.Free();
        }
        if (diagnosticsHandle.IsAllocated)
        {
            diagnosticsHandle.Free();
        }
        if (hr != 0)
        {
            LogLine(2, "shell load failed hr=0x" + static_cast<unsigned>(hr).ToString("X8"));
            return ExitCodes::ShellLoadFailure;
        }
        return exitCode;
    }

    // Hands a managed error to the shell's ReportError callback (error box and log); never throws.
    static void ReportError(ErrorResult error)
    {
        try
        {
            pin_ptr<const wchar_t> chars = error.Message != nullptr ? PtrToStringChars(error.Message) : nullptr;
            WsResult native = {};
            wsa::interop::MakeResult(&native, error.Code, chars);
            WsBridge_ReportError(&native);
        }
        catch (Exception^ e)
        {
            LogLine(2, "report error failed: " + e->GetType()->Name);
        }
    }

internal:
    static void LogLine(int level, String^ text)
    {
        IInteropLog^ log = s_log;
        if (log == nullptr)
        {
            return;
        }
        try
        {
            if (level == 2) { log->Error(text); }
            else if (level == 1) { log->Warn(text); }
            else { log->Info(text); }
        }
        catch (Exception^)
        {
        }
    }

private:
    static IInteropLog^ s_log;
};

}
}

extern "C" long WsBridge_Log(int level, const wchar_t* text)
{
    if (text == nullptr)
    {
        return static_cast<long>(E_POINTER);
    }
    Workshop::Bridge::BridgeHost::LogLine(level, gcnew System::String(text));
    return 0;
}
