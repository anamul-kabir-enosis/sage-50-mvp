#pragma once

#include "../WorkshopCommon.h"
#include "InteropTypes.h"

// Input is the raw trainee text. Pointers, not fixed buffers, so that a value longer than
// the rule limit is seen by the managed validation and refused, never silently truncated.
struct WsProvisionRequest
{
    unsigned structSize;
    const wchar_t* displayName;
    const wchar_t* code;
    const wchar_t* firstPostingDate;
    GUID sessionToken;
};

// Result of a delivered provisioning outcome. The export returns kSuccess when the outcome was
// delivered here (succeeded = 0 or 1); a non-zero return means the call itself did not complete.
// category is the stable FR-014 code (ProvisionResultMapping.BridgeCode), 0 on success.
struct WsProvisionResult
{
    unsigned structSize;
    int succeeded;
    int category;
    GUID operationId;
    GUID companyId;
    int schemaVersion;
    wchar_t message[1025];
};

// Called once per step boundary on the calling STA thread, so the window can pump messages (FR-015).
typedef void(__cdecl* WsProvisionProgressFn)(const wchar_t* step, void* context);

extern "C" WSA_BRIDGE_API long WsBridge_ProvisionCompany(
    const WsProvisionRequest* request,
    WsProvisionProgressFn progress,
    void* progressContext,
    WsProvisionResult* out);
