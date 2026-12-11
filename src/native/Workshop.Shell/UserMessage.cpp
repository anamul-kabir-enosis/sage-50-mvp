#include "UserMessage.h"

namespace wsa
{
namespace shell
{

namespace
{
// Same text as IDS_NOT_AVAILABLE_YET; a constant so native tests need no resource module.
const wchar_t* const kNotAvailableYet = L"Not available yet";
}

void NotAvailableYet(IUserNotifier& notifier)
{
    notifier.Show(kNotAvailableYet);
}

}
}
