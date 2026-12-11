#include "pch.h"
#include "ShellApp.h"
#include "ShellApi.h"
#include "interop/InteropTypes.h"
#include "ShellCallbacks.h"
#include "MainFrm.h"

ShellApp theApp;

BOOL ShellApp::InitInstance()
{
    return CWinApp::InitInstance();
}

extern "C" long WsShell_Run(const WsShellRunArgs* args)
{
    AFX_MANAGE_STATE(AfxGetStaticModuleState());
    if (args == nullptr)
    {
        return static_cast<long>(E_POINTER);
    }
    wsa::shell::LogLine(0, L"[trace] CP03 WsShell_Run");

    const WsStartInfo* startInfo = args->structSize >= sizeof(WsShellRunArgs) ? args->startInfo : nullptr;
    if (startInfo != nullptr && startInfo->structSize >= sizeof(WsStartInfo) && (startInfo->flags & kWsStartShellFailure) != 0)
    {
        wsa::shell::LogLine(2, L"shell.start_failure fault: the shell does not start");
        return kWsShellStartFailureExitCode;
    }

    wsa::shell::RegisterNativeCallbacks();
    MainFrame* frame = new MainFrame(true);
    if (!frame->Open())
    {
        delete frame;
        return kWsShellStartFailureExitCode;
    }
    theApp.m_pMainWnd = frame;
    long code = static_cast<long>(theApp.Run());
    wsa::shell::LogLine(0, L"[trace] CP11 WsShell_Run return");
    return code;
}
