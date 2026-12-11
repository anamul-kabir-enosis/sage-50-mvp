#pragma once

#pragma managed(push, off)
#include <cwchar>
#include "InteropTypes.h"

namespace wsa
{
namespace interop
{

inline void MakeResult(WsResult* out, long code, const wchar_t* messageOrNull)
{
    out->structSize = sizeof(WsResult);
    out->code = code;
    out->message[0] = L'\0';
    if (messageOrNull == nullptr)
    {
        return;
    }
    std::size_t length = 0;
    while (length < kMaxMessage && messageOrNull[length] != L'\0')
    {
        out->message[length] = messageOrNull[length];
        ++length;
    }
    out->message[length] = L'\0';
}

inline bool IsSuccess(const WsResult& r)
{
    return r.code == kSuccess;
}

}
}
#pragma managed(pop)
