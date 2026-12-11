#include "pch.h"
#include "PostingApi.h"

extern "C" long WsPosting_GetVersion(unsigned* version)
{
    if (version == nullptr)
    {
        return static_cast<long>(E_POINTER);
    }
    *version = 1;
    return 0;
}
