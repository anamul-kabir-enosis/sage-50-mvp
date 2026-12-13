#include "CommandHandlers.h"
#include "com/SessionStatusCommand.h"
#include "ids_shell.h"

namespace CmdSession
{

void OnSessionStatus(wsa::shell::IUserNotifier&, ActivateSessionStatus)
{
}

void DumpCounters()
{
}

}

namespace wsa
{
namespace shell
{
namespace cmd
{

void CompanySessionStatus(IUserNotifier& notifier)
{
    NotAvailableYet(notifier);
}

const StubCommand* StubCommandTable(std::size_t* count)
{
    static const StubCommand kTable[] = {
        { ID_COMPANY_CREATE, &CompanyCreate },
        { ID_COMPANY_OPEN, &CompanyOpen },
        { ID_COMPANY_CLOSE, &CompanyClose },
        { ID_COMPANY_SWITCH, &CompanySwitch },
        { ID_COMPANY_SESSION_STATUS, &CompanySessionStatus },
        { ID_MAINTAIN_CUSTOMERS, &MaintainCustomers },
        { ID_MAINTAIN_VENDORS, &MaintainVendors },
        { ID_MAINTAIN_STOCK_ITEMS, &MaintainStockItems },
        { ID_TASKS_NEW_SALES_INVOICE, &TasksNewSalesInvoice },
        { ID_LISTS_SALES_INVOICES, &ListsSalesInvoices },
    };
    *count = sizeof(kTable) / sizeof(kTable[0]);
    return kTable;
}

}
}
}
