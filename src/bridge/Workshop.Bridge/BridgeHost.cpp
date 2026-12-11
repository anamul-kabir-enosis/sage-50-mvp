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
#pragma managed(pop)
