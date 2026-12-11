#pragma once

#include "WorkshopCommon.h"

struct WsShellRunArgs
{
    unsigned structSize;
    unsigned flags;
};

extern "C" WSA_SHELL_API long WsShell_Run(const WsShellRunArgs* args);
