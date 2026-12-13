#pragma once

#include <windows.h>
#include <oleauto.h>
#include <memory>
#include <string>

#include "AdoError.h"

namespace wsa
{
namespace nativedata
{

// The only way to name a database (FR-009).
class DatabaseName
{
public:
    static bool TryCreate(const std::wstring& text, DatabaseName& out, std::wstring& error);
    const std::wstring& Value() const;
    std::wstring QuotedIdentifier() const;

private:
    std::wstring m_value;
};

struct ConnectionSettings
{
    std::wstring host = L"localhost";
    unsigned port = 5432;
    std::wstring role;
    std::wstring password;
    std::wstring driverName = L"PostgreSQL Unicode(x86)";
    unsigned connectTimeoutSeconds = 5;
    std::wstring sessionTimeZone;
};

class AdoConnection
{
public:
    AdoConnection();
    AdoConnection(AdoConnection&& other) noexcept;
    AdoConnection& operator=(AdoConnection&& other) noexcept;
    AdoConnection(const AdoConnection&) = delete;
    AdoConnection& operator=(const AdoConnection&) = delete;
    ~AdoConnection();

    bool IsOpen() const;
    void Close();

    struct Impl;
    std::unique_ptr<Impl> impl;
};

struct AdoOpenResult
{
    bool ok = false;
    AdoConnection connection;
    AdoError error;
};

class AdoConnectionFactory
{
public:
    static std::wstring BuildConnectionString(const ConnectionSettings& settings, const DatabaseName& database);
    static std::wstring BuildRedactedConnectionString(const ConnectionSettings& settings, const DatabaseName& database);
    static AdoOpenResult Open(const ConnectionSettings& settings, const DatabaseName& database);
};

bool ReadProofRowCanonical(AdoConnection& connection, std::wstring& line, AdoError& error);

std::wstring FormatCanonicalProofRow(int id, const std::wstring& label, const DECIMAL& amount, DATE created);

}
}
