#pragma once

#include <windows.h>
#include <string>

namespace wsa
{
namespace nativedata
{

struct ConnectionSettings;

// DriverMissing exists on the native path only; the managed enum has no such member.
enum class ErrorKind
{
    None = 0,
    DbUnavailable,
    AuthFailed,
    DriverMissing,
    Other
};

struct AdoError
{
    ErrorKind kind = ErrorKind::None;
    std::wstring message;
    long hresult = 0;
    std::wstring sqlState;
};

AdoError MapAdoFailure(long hresult, const std::wstring& sqlState, const std::wstring& description,
                       const ConnectionSettings& context);

std::wstring Redact(const std::wstring& text, const std::wstring& password);

}
}
