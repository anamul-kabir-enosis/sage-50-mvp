#include "pch.h"
#include <vcclr.h>
#include "WorkshopCommon.h"

#pragma managed(push, off)
#include "com/SessionStatusSelfTest.h"
#pragma managed(pop)

namespace
{
void SelfTestSink(int level, const wchar_t* text);
}

namespace Workshop
{
namespace Bridge
{

using namespace System;
using namespace Workshop::ComServices;
using namespace Workshop::Contracts::Interop;

/// Launcher and self-test entry to the session-status service.
public ref class SessionStatusBridge abstract sealed
{
public:
    static void Start(IInteropLog^ log, bool registerService)
    {
        s_log = log;
        SessionStatusHost::Start(log, registerService);
    }

    static bool Stop()
    {
        return SessionStatusHost::Stop();
    }

    static bool RunSelfTest()
    {
        bool passed = SessionStatusSelfTest::CheckShippedSource(&SelfTestSink);
#ifdef _DEBUG
        SessionStatusHost::UseProbeSource(true);
        try
        {
            passed = SessionStatusSelfTest::CheckProbeSource(&SelfTestSink) && passed;
        }
        finally
        {
            SessionStatusHost::UseProbeSource(false);
        }
#endif
        return passed;
    }

    static bool VerifyRevoked()
    {
        return SessionStatusSelfTest::CheckRevoked(&SelfTestSink);
    }

internal:
    // Never throws: the native self-test calls it through SelfTestSink.
    static void LogSelfTest(int level, const wchar_t* text)
    {
        try
        {
            if (s_log == nullptr)
            {
                return;
            }
            String^ line = gcnew String(text);
            if (level == 2) { s_log->Error(line); }
            else if (level == 1) { s_log->Warn(line); }
            else { s_log->Info(line); }
        }
        catch (Exception^)
        {
        }
    }

private:
    static IInteropLog^ s_log;
};

}
}

namespace
{
void SelfTestSink(int level, const wchar_t* text)
{
    Workshop::Bridge::SessionStatusBridge::LogSelfTest(level, text);
}
}

#ifdef _DEBUG
// The shell resolves it by name (CmdSession::DumpCounters); no exception crosses it.
extern "C" WSA_BRIDGE_API long WsBridge_DumpSessionCounters()
{
    try
    {
        Workshop::ComServices::SessionStatusHost::DumpCounters();
        return 0;
    }
    catch (System::Exception^ e)
    {
        return e->HResult;
    }
}
#endif
