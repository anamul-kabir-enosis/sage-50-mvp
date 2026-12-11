#include "pch.h"
#include "ShellApp.h"
#include "ShellApi.h"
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
    MainFrame* frame = new MainFrame(true);
    if (!frame->Open())
    {
        delete frame;
        return static_cast<long>(E_FAIL);
    }
    theApp.m_pMainWnd = frame;
    return static_cast<long>(theApp.Run());
}
