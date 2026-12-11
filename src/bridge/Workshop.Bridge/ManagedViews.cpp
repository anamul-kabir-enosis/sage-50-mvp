#include "pch.h"
#include "ManagedViews.h"

#pragma managed(push, off)
// Skeleton (T105): returns the code without converting the message; replaced by T100.
extern "C" long WsBridge_RoundTripResult(long code, const wchar_t* messageOrNull, WsResult* out)
{
    (void)messageOrNull;
    if (out == nullptr)
    {
        return static_cast<long>(E_POINTER);
    }
    out->structSize = sizeof(WsResult);
    out->code = code;
    out->message[0] = L'\0';
    return 0;
}
#pragma managed(pop)
