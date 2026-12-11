#pragma once

#include <string>
#include "InteropTypes.h"

#pragma managed(push, off)
namespace wsa
{
namespace interop
{

// Skeleton (T104): returns success without guarding; replaced by T080.
template <class Fn>
void GuardCall(Fn&& fn, WsResult* out, std::wstring* detail)
{
    (void)fn;
    (void)detail;
    out->structSize = sizeof(WsResult);
    out->code = kSuccess;
    out->message[0] = L'\0';
}

}
}
#pragma managed(pop)
