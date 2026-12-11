#include "pch.h"
#include "TasksApi.h"

static AFX_EXTENSION_MODULE g_tasksModule = { FALSE, nullptr };

extern "C" int APIENTRY DllMain(HINSTANCE instance, DWORD reason, LPVOID)
{
    if (reason == DLL_PROCESS_ATTACH)
    {
        if (!AfxInitExtensionModule(g_tasksModule, instance))
        {
            return 0;
        }
        new CDynLinkLibrary(g_tasksModule);
    }
    else if (reason == DLL_PROCESS_DETACH)
    {
        AfxTermExtensionModule(g_tasksModule);
    }
    return 1;
}

extern "C" long WsTasks_GetVersion(unsigned* version)
{
    // Extension DLL: AFX_MANAGE_STATE would link the regular-DLL DllMain (LNK2005).
    if (version == nullptr)
    {
        return static_cast<long>(E_POINTER);
    }
    *version = 1;
    return 0;
}
