#pragma once

namespace wsa
{
namespace shell
{

// Writes a line to the launcher log through the bridge; falls back to the debugger output when the bridge is not loaded.
void LogLine(int level, const wchar_t* text);

// Registers the shell's callback table with the bridge when the bridge is loaded in this process.
void RegisterNativeCallbacks();

}
}
