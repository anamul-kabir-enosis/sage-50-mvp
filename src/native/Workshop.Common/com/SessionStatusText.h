#pragma once

#include <cwchar>
#include <string>

namespace SessionStatusText
{

inline std::wstring StateName(long state)
{
    switch (state)
    {
    case 0: return L"No company";
    case 1: return L"Opening";
    case 2: return L"Ready";
    case 3: return L"Closing";
    default: return L"Unknown (" + std::to_wstring(state) + L")";
    }
}

// The company and token lines appear only when the service reports them. A null string counts as empty.
inline std::wstring Status(long state, const wchar_t* code, const wchar_t* displayName, const wchar_t* token)
{
    std::wstring text = L"Session status: " + StateName(state);
    if (code != nullptr && *code != L'\0')
    {
        text += L"\nCompany: ";
        text += code;
        text += L" — ";
        text += displayName == nullptr ? L"" : displayName;
    }
    if (token != nullptr && *token != L'\0')
    {
        text += L"\nSession token: ";
        text += token;
    }
    return text;
}

inline std::wstring ReadError(long hr)
{
    wchar_t text[128] = {};
    swprintf_s(text, L"The session status could not be read from the session-status service (error 0x%08lX).",
        static_cast<unsigned long>(hr));
    return text;
}

}
