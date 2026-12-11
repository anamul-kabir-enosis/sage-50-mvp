#pragma once

#include "InteropTypes.h"

namespace wsa
{
namespace interop
{

// Skeleton (T103): deliberately wrong so the first tests fail on assertion; replaced by T079.
inline void MakeResult(WsResult* out, long code, const wchar_t* messageOrNull)
{
    (void)code;
    (void)messageOrNull;
    out->structSize = sizeof(WsResult);
    out->code = kUnexpected;
    out->message[0] = L'\0';
}

inline bool IsSuccess(const WsResult& r)
{
    (void)r;
    return false;
}

}
}
