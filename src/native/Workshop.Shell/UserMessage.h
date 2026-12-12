#pragma once

#include <windows.h>
#include <string>
#include "WorkshopCommon.h"

namespace wsa
{
namespace shell
{

struct IUserNotifier
{
    virtual void Show(const wchar_t* text) = 0;

    virtual void ShowInfo(HWND owner, const wchar_t* text)
    {
        (void)owner;
        Show(text);
    }

    virtual void ShowError(HWND owner, long code, const wchar_t* message)
    {
        (void)owner;
        std::wstring text = L"Error " + std::to_wstring(code) + L": " + (message != nullptr ? message : L"");
        Show(text.c_str());
    }

protected:
    ~IUserNotifier() = default;
};

WSA_SHELL_API void NotAvailableYet(IUserNotifier& notifier);

}
}
