#pragma once

#include "WorkshopCommon.h"

namespace wsa
{
namespace shell
{

struct IUserNotifier
{
    virtual void Show(const wchar_t* text) = 0;

protected:
    ~IUserNotifier() = default;
};

WSA_SHELL_API void NotAvailableYet(IUserNotifier& notifier);

}
}
