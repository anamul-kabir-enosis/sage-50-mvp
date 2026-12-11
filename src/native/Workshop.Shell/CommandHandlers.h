#pragma once

#include <cstddef>

#include "UserMessage.h"

namespace wsa
{
namespace shell
{
namespace cmd
{

WSA_SHELL_API void CompanyCreate(IUserNotifier& notifier);
WSA_SHELL_API void CompanyOpen(IUserNotifier& notifier);
WSA_SHELL_API void CompanyClose(IUserNotifier& notifier);
WSA_SHELL_API void CompanySwitch(IUserNotifier& notifier);
WSA_SHELL_API void CompanySessionStatus(IUserNotifier& notifier);
WSA_SHELL_API void MaintainCustomers(IUserNotifier& notifier);
WSA_SHELL_API void MaintainVendors(IUserNotifier& notifier);
WSA_SHELL_API void MaintainStockItems(IUserNotifier& notifier);
WSA_SHELL_API void TasksNewSalesInvoice(IUserNotifier& notifier);
WSA_SHELL_API void ListsSalesInvoices(IUserNotifier& notifier);

struct StubCommand
{
    unsigned id;
    void (*handler)(IUserNotifier&);
};

// Every stub command with its menu command id (Exit is not a stub).
WSA_SHELL_API const StubCommand* StubCommandTable(std::size_t* count);

}
}
}
