#pragma once

#include "WorkshopCommon.h"
struct WsStartInfo;

struct WsShellRunArgs
{
    unsigned structSize;
    unsigned flags;
    const WsStartInfo* startInfo;
};

constexpr unsigned kWsStartSelfTest = 1u;
constexpr unsigned kWsStartShellFailure = 2u;
constexpr long kWsShellStartFailureExitCode = 10;

extern "C" WSA_SHELL_API long WsShell_Run(const WsShellRunArgs* args);
