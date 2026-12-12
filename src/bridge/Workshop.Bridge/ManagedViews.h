#pragma once

#include "WorkshopCommon.h"
#include "interop/InteropTypes.h"

// Native-signature round trip of a native code and message through System::String (T105 skeleton, T100 real body).
extern "C" WSA_BRIDGE_API long WsBridge_RoundTripResult(long code, const wchar_t* messageOrNull, WsResult* out);

extern "C" WSA_BRIDGE_API long WsBridge_OpenView(const WsViewRequest* request, WsResult* out);
extern "C" WSA_BRIDGE_API long WsBridge_CloseAllViews(WsResult* out);
extern "C" WSA_BRIDGE_API long WsBridge_PreTranslateMessage(const MSG* msg, int* handled, WsResult* out);
extern "C" WSA_BRIDGE_API long WsBridge_RunDiagnostic(int which, WsResult* out);

// Translates a native error result to an interop exception and hands it to the diagnostics object (Debug only; no-op without one).
extern "C" WSA_BRIDGE_API long WsBridge_DeliverNativeResult(const WsResult* result, WsResult* out);

// Bridge-internal: hands the view factory and the diagnostics object to the view table as GCHandle pointers (null clears them).
void WsBridge_ConfigureViews(void* viewFactoryHandle, void* diagnosticsHandle);
