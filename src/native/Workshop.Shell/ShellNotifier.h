#pragma once

#include "UserMessage.h"

namespace wsa
{
namespace shell
{

constexpr const wchar_t* kInfoCaption = L"Workshop Accounting";
constexpr const wchar_t* kErrorCaption = L"Workshop Accounting \u2014 Error";

class MessageBoxNotifier : public IUserNotifier
{
public:
    void Show(const wchar_t* text) override
    {
        AfxMessageBox(text, MB_OK | MB_ICONINFORMATION);
    }

    void ShowInfo(HWND owner, const wchar_t* text) override
    {
        ::MessageBoxW(owner, text, kInfoCaption, MB_OK | MB_ICONINFORMATION);
    }

    void ShowError(HWND owner, long code, const wchar_t* message) override
    {
        std::wstring text = L"Error " + std::to_wstring(code) + L": " + (message != nullptr ? message : L"");
        ::MessageBoxW(owner, text.c_str(), kErrorCaption, MB_OK | MB_ICONERROR);
    }
};

}
}
