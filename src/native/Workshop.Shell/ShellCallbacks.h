#pragma once

struct WsResult;

namespace wsa
{
namespace shell
{

// Writes a line to the launcher log through the bridge; falls back to the debugger output when the bridge is not loaded.
void LogLine(int level, const wchar_t* text);

// Registers the shell's callback table with the bridge when the bridge is loaded in this process.
void RegisterNativeCallbacks();

// Bridge calls, resolved with GetProcAddress so a host without the bridge (rundll32 test host) never loads the CLR.
// OpenView returns false when the bridge is not loaded; otherwise it fills out and returns true.
bool OpenView(int viewId, WsResult* out);
void CloseAllViews();
bool PreTranslate(const MSG* msg);
bool RunDiagnostic(int which, WsResult* out);

// Hands a native error result to managed diagnostics through the bridge; returns false when the bridge is not loaded.
bool DeliverNativeResult(const WsResult* result, WsResult* out);

// Shows the error box owned by the main frame and logs the error.
void ReportError(long code, const wchar_t* message);

}
}
