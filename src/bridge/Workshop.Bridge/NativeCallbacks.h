#pragma once

#include "WorkshopCommon.h"
#include "interop/InteropTypes.h"

struct WsNativeCallbacks
{
    unsigned structSize;
    void* context;
    void (*RunTask)(void* ctx, const WsTaskRequest* req, WsResult* out);
    void (*ReportError)(void* ctx, const WsResult* error);
    HWND (*GetMainFrame)(void* ctx);
    void (*Log)(void* ctx, int level, const wchar_t* text);
};

extern "C" WSA_BRIDGE_API long WsBridge_RegisterNativeCallbacks(const WsNativeCallbacks* table);
extern "C" WSA_BRIDGE_API long WsBridge_Log(int level, const wchar_t* text);

// Bridge-internal accessor: the registered table, or nullptr before registration.
const WsNativeCallbacks* WsBridge_GetNativeCallbacks();

// Bridge-internal: self-test mode makes every ShowMessage task request silent.
void WsBridge_SetSelfTest(bool selfTest);

// Bridge-internal: GCHandle pointer of the INativeTaskInvoker implementation (one per process).
void* WsBridge_GetTaskInvokerHandle();
