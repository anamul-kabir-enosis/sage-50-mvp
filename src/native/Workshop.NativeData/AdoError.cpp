#include "pch.h"

#include <cwctype>
#include <cstdio>

#include "AdoConnectionFactory.h"
#include "AdoError.h"

namespace wsa
{
namespace nativedata
{

namespace
{

std::wstring Lower(const std::wstring& text)
{
    std::wstring out = text;
    for (wchar_t& c : out)
    {
        c = static_cast<wchar_t>(std::towlower(c));
    }
    return out;
}

bool Has(const std::wstring& lowerText, const wchar_t* part)
{
    return lowerText.find(part) != std::wstring::npos;
}

// psqlODBC reports a missing database with the connection SQLSTATE 08001, so only the server text tells it apart.
bool IsMissingDatabase(const std::wstring& lowerText)
{
    const size_t start = lowerText.find(L"database \"");
    return start != std::wstring::npos && lowerText.find(L"\" does not exist", start) != std::wstring::npos;
}

std::wstring HexOf(long value)
{
    wchar_t buffer[16];
    swprintf_s(buffer, L"0x%08lX", static_cast<unsigned long>(value));
    return buffer;
}

std::wstring HostPort(const ConnectionSettings& context)
{
    return context.host + L":" + std::to_wstring(context.port);
}

}

AdoError MapAdoFailure(long hresult, const std::wstring& sqlState, const std::wstring& description,
                       const ConnectionSettings& context)
{
    AdoError error;
    error.hresult = hresult;
    error.sqlState = sqlState;

    const std::wstring text = Lower(description);
    const std::wstring state = Lower(sqlState);
    const bool authState = state.size() >= 2 && state.compare(0, 2, L"28") == 0;

    if (state == L"im002" || Has(text, L"data source name not found"))
    {
        error.kind = ErrorKind::DriverMissing;
        error.message = L"ODBC driver \"" + context.driverName +
                        L"\" is not registered for 32-bit programs. Install the pinned x86 psqlODBC (see docs/dependencies.md).";
    }
    else if (authState || Has(text, L"password authentication failed"))
    {
        error.kind = ErrorKind::AuthFailed;
        error.message = L"Authentication failed for role \"" + context.role + L"\" on " + HostPort(context) +
                        L". Check the role password in the environment.";
    }
    else if (!IsMissingDatabase(text) &&
             (state == L"08001" || state == L"08004" || state == L"08s01" || state == L"57p03" || Has(text, L"refused") ||
              Has(text, L"could not connect") || Has(text, L"timeout") || Has(text, L"timed out")))
    {
        error.kind = ErrorKind::DbUnavailable;
        error.message = L"Cannot reach PostgreSQL at " + HostPort(context) +
                        L". Check that the service is running and the port is right.";
    }
    else
    {
        error.kind = ErrorKind::Other;
        std::wstring detail = Redact(description, context.password);
        while (!detail.empty() && detail.back() == L'.')
        {
            detail.pop_back();
        }
        error.message = L"Database error " + (sqlState.empty() ? HexOf(hresult) : sqlState) + L": " + detail + L".";
    }
    return error;
}

std::wstring Redact(const std::wstring& text, const std::wstring& password)
{
    std::wstring out;
    const std::wstring lower = Lower(text);
    size_t i = 0;
    while (i < text.size())
    {
        if (lower.compare(i, 4, L"pwd=") == 0)
        {
            out += text.substr(i, 4);
            i += 4;
            if (i < text.size() && text[i] == L'{')
            {
                ++i;
                while (i < text.size())
                {
                    if (text[i] == L'}' && i + 1 < text.size() && text[i + 1] == L'}')
                    {
                        i += 2;
                    }
                    else if (text[i] == L'}')
                    {
                        ++i;
                        break;
                    }
                    else
                    {
                        ++i;
                    }
                }
            }
            else
            {
                while (i < text.size() && text[i] != L';')
                {
                    ++i;
                }
            }
            out += L"***";
        }
        else
        {
            out += text[i++];
        }
    }

    if (!password.empty())
    {
        size_t at = 0;
        while ((at = out.find(password, at)) != std::wstring::npos)
        {
            out.replace(at, password.size(), L"***");
            at += 3;
        }
    }
    return out;
}

}
}
