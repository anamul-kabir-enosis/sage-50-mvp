#include "pch.h"
#include "ShellApp.h"
#include "ShellApi.h"
#include "interop/InteropTypes.h"
#include "interop/ErrorGuard.h"
#include "ShellCallbacks.h"
#include "MainFrm.h"
#include "resource.h"

ShellApp theApp;

BOOL ShellApp::InitInstance()
{
    return CWinApp::InitInstance();
}

static long RunShell(const WsShellRunArgs* args)
{
    if (args == nullptr)
    {
        return static_cast<long>(E_POINTER);
    }
    wsa::shell::LogLine(0, L"[trace] CP03 WsShell_Run");

#if defined(WSA_TEST_HOOKS) || defined(_DEBUG)
    const WsStartInfo* startInfo = args->structSize >= sizeof(WsShellRunArgs) ? args->startInfo : nullptr;
#endif
#ifdef WSA_TEST_HOOKS
    if (startInfo != nullptr && startInfo->structSize >= sizeof(WsStartInfo) && (startInfo->flags & kWsStartShellFailure) != 0)
    {
        wsa::shell::LogLine(2, L"shell.start_failure fault: the shell does not start");
        return kWsShellStartFailureExitCode;
    }
#endif

    wsa::shell::RegisterNativeCallbacks();
    MainFrame* frame = new MainFrame(true);
    if (!frame->Open())
    {
        delete frame;
        return kWsShellStartFailureExitCode;
    }
    theApp.m_pMainWnd = frame;
#ifdef _DEBUG
    if (startInfo != nullptr && startInfo->structSize >= sizeof(WsStartInfo) && (startInfo->flags & kWsStartSelfTest) != 0)
    {
        frame->PostMessage(WM_COMMAND, ID_DIAG_SELFTEST);
    }
#endif
    long code = static_cast<long>(theApp.Run());
    wsa::shell::LogLine(0, L"[trace] CP11 WsShell_Run return");
    return code;
}

extern "C" long WsShell_Run(const WsShellRunArgs* args)
{
    AFX_MANAGE_STATE(AfxGetStaticModuleState());
    long code = kWsShellStartFailureExitCode;
    WsResult guarded = {};
    std::wstring detail;
    wsa::interop::GuardCall([args, &code] { code = RunShell(args); }, &guarded, &detail);
    if (guarded.code != 0)
    {
        wsa::shell::LogLine(2, (L"native exception: " + detail).c_str());
        return kWsShellStartFailureExitCode;
    }
    return code;
}

BOOL ShellApp::PreTranslateMessage(MSG* pMsg)
{
    bool handled = false;
    WsResult guarded = {};
    std::wstring detail;
    wsa::interop::GuardCall([pMsg, &handled]
    {
        handled = pMsg->message >= WM_KEYFIRST && pMsg->message <= WM_KEYLAST && wsa::shell::PreTranslate(pMsg);
    }, &guarded, &detail);
    if (guarded.code != 0)
    {
        wsa::shell::LogLine(2, (L"native exception: " + detail).c_str());
    }
    if (handled)
    {
        return TRUE;
    }
    return CWinApp::PreTranslateMessage(pMsg);
}
