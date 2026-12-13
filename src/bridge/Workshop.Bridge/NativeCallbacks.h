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

// Bridge-internal: hands a translated result to the shell's ReportError callback; an escape from the callback is contained.
void WsBridge_ReportError(const WsResult* error);

// Calls the caller's RunTask callback under GuardCall so no native exception reaches managed code; exported for the native tests.
extern "C" WSA_BRIDGE_API long WsBridge_RunTaskGuarded(const WsNativeCallbacks* callbacks, const WsTaskRequest* request, WsResult* out);