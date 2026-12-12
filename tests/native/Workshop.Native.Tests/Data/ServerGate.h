#pragma once

#include <windows.h>
#include <CppUnitTest.h>
#include <string>

namespace Workshop
{
namespace Native
{
namespace Data
{

// The native test adapter ignores TestCategory, so a plain unit run (no passwords) reaches the server tests too.
inline bool SkipWithoutPassword(const wchar_t* variable)
{
    // With no buffer the call returns 0 when the variable is unset and 1 when it is empty.
    if (GetEnvironmentVariableW(variable, nullptr, 0) > 1)
    {
        return false;
    }
    const std::wstring message = std::wstring(L"skipped: ") + variable + L" is not set; this test needs the database side.";
    Microsoft::VisualStudio::CppUnitTestFramework::Logger::WriteMessage(message.c_str());
    return true;
}

}
}
}
