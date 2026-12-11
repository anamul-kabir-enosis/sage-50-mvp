#include "pch.h"
#include "MainFrm.h"

#ifdef WSA_TEST_HOOKS

#pragma comment(linker, "/EXPORT:WsShell_TestHost=_WsShell_TestHost@16")

extern "C" void CALLBACK WsShell_TestHost(HWND, HINSTANCE, LPSTR, int)
{
    AFX_MANAGE_STATE(AfxGetStaticModuleState());
    ShellRunFrame();
}

#endif
