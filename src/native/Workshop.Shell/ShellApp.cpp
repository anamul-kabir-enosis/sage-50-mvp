#include "pch.h"
#include "ShellApp.h"
#include "ShellApi.h"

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
    return 0;
}
