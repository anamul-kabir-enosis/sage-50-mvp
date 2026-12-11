#include "CommandHandlers.h"

namespace wsa
{
namespace shell
{
namespace cmd
{

void CompanySessionStatus(IUserNotifier& notifier)
{
    (void)notifier;
}

const StubCommand* StubCommandTable(std::size_t* count)
{
    *count = 0;
    return nullptr;
}

}
}
}
