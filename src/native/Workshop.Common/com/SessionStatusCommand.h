#pragma once

#include "WorkshopSessionCom.h"

namespace wsa
{
namespace shell
{
struct IUserNotifier;
}
}

namespace CmdSession
{

typedef HRESULT (*ActivateSessionStatus)(IWorkshopSessionStatus** status);

// Activates the session-status service once, reads it and shows the answer through the notifier.
void OnSessionStatus(wsa::shell::IUserNotifier& notifier, ActivateSessionStatus activate);

// Writes the instance counters of the service to the log.
void DumpCounters();

}
