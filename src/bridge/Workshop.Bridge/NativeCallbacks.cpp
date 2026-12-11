#include "pch.h"
#include "NativeCallbacks.h"

#pragma managed(push, off)
namespace
{
WsNativeCallbacks g_callbacks = {};
bool g_registered = false;
}

extern "C" long WsBridge_RegisterNativeCallbacks(const WsNativeCallbacks* table)
{
    if (table == nullptr || table->structSize < sizeof(WsNativeCallbacks))
    {
        return wsa::interop::kUnexpected;
    }
    g_callbacks = *table;
    g_registered = true;
    return 0;
}

const WsNativeCallbacks* WsBridge_GetNativeCallbacks()
{
    return g_registered ? &g_callbacks : nullptr;
}
#pragma managed(pop)
