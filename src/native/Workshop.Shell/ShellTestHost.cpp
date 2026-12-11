#include "pch.h"

#ifdef WSA_TEST_HOOKS

#pragma comment(linker, "/EXPORT:WsShell_TestHost=_WsShell_TestHost@16")

extern "C" void CALLBACK WsShell_TestHost(HWND, HINSTANCE, LPSTR, int)
{
    AFX_MANAGE_STATE(AfxGetStaticModuleState());
    // The main frame and its message loop arrive with WSA-02 T052.
}

#endif
