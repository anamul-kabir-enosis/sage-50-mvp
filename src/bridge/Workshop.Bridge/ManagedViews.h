#pragma once

#include "WorkshopCommon.h"
#include "interop/InteropTypes.h"

// Native-signature round trip of a native code and message through System::String (T105 skeleton, T100 real body).
extern "C" WSA_BRIDGE_API long WsBridge_RoundTripResult(long code, const wchar_t* messageOrNull, WsResult* out);
