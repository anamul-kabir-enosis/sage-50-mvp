#include "pch.h"

#include <comdef.h>
#include <cmath>
#include <cwchar>

#include "AdoConnectionFactory.h"

#pragma warning(push)
#pragma warning(disable : 4471)
#import "libid:B691E011-1797-432E-907A-4D8C69339129" version("6.1") no_namespace rename("EOF", "adoEOF")
#pragma warning(pop)

namespace wsa
{
namespace nativedata
{

struct AdoConnection::Impl
{
    _ConnectionPtr connection;
    ConnectionSettings context; // for failure messages; the password is not kept
};

namespace
{

const wchar_t kForm[] = L"use 1 to 63 characters of a-z, 0-9 and _.";

std::wstring Braced(const std::wstring& value)
{
    std::wstring out = L"{";
    for (const wchar_t c : value)
    {
        out += c;
        if (c == L'}')
        {
            out += c;
        }
    }
    out += L"}";
    return out;
}

std::wstring Build(const ConnectionSettings& settings, const DatabaseName& database, const std::wstring& password, bool braceQuotePassword = true)
{
    // psqlODBC passes braces on Uid and Server to libpq literally; quote each only when it holds a separator.
    const auto guarded = [](const std::wstring& value) {
        return value.find_first_of(L";{}") == std::wstring::npos ? value : Braced(value);
    };
    const std::wstring host = guarded(settings.host);
    const std::wstring role = guarded(settings.role);
    std::wstring text = L"Driver=" + Braced(settings.driverName) + L";Server=" + host + L";Port=" +
                        std::to_wstring(settings.port) + L";Database=" + database.Value() + L";Uid=" +
                        role + L";Pwd=" + (braceQuotePassword ? Braced(password) : password) + L";";
    if (!settings.sessionTimeZone.empty())
    {
        std::wstring zone;
        for (const wchar_t c : settings.sessionTimeZone)
        {
            zone += c;
            if (c == L'\'')
            {
                zone += c;
            }
        }
        text += L"ConnSettings=" + Braced(L"SET TIME ZONE '" + zone + L"'") + L";";
    }
    return text;
}

// Maps a COM failure with the first provider error of the connection, when there is one.
AdoError FromComError(const _com_error& comError, const _ConnectionPtr& connection, const ConnectionSettings& context)
{
    std::wstring sqlState;
    std::wstring description = comError.Description().length() > 0 ? std::wstring(comError.Description()) : std::wstring(comError.ErrorMessage());
    try
    {
        if (connection != nullptr && connection->Errors->Count > 0)
        {
            ErrorPtr first = connection->Errors->GetItem(_variant_t(0L));
            sqlState = std::wstring(first->SQLState);
            description = std::wstring(first->Description);
        }
    }
    catch (const _com_error&)
    {
    }
    return MapAdoFailure(comError.Error(), sqlState, description, context);
}

AdoError ReadFailure(const wchar_t* reason)
{
    AdoError error;
    error.kind = ErrorKind::Other;
    error.message = std::wstring(L"Database error reading the proof row: ") + reason + L".";
    return error;
}

_variant_t FieldValue(const _RecordsetPtr& records, long index)
{
    return records->Fields->GetItem(_variant_t(index))->Value;
}

// Calendar day of a VT_DATE; the time of day is dropped and no time zone is involved.
bool CalendarDate(DATE value, SYSTEMTIME& parts)
{
    const double kYear1 = -693593.0;   // 0001-01-01
    const double kYear100 = -657434.0; // first day VariantTimeToSystemTime accepts
    const double kCycle = 146097.0;    // days of one 400-year Gregorian cycle

    const double day = std::trunc(value);
    if (!(day >= kYear1))
    {
        return false;
    }
    const bool early = day < kYear100;
    if (!VariantTimeToSystemTime(early ? day + kCycle : day, &parts))
    {
        return false;
    }
    if (early)
    {
        parts.wYear = static_cast<WORD>(parts.wYear - 400);
    }
    return true;
}

}

bool DatabaseName::TryCreate(const std::wstring& text, DatabaseName& out, std::wstring& error)
{
    if (text.empty())
    {
        error = std::wstring(L"Database name is empty: ") + kForm;
        return false;
    }
    for (const wchar_t c : text)
    {
        const bool allowed = (c >= L'a' && c <= L'z') || (c >= L'0' && c <= L'9') || c == L'_';
        if (!allowed)
        {
            error = std::wstring(L"Database name contains the character '") + c + L"': " + kForm;
            return false;
        }
    }
    if (text.size() > 63)
    {
        error = L"Database name has " + std::to_wstring(text.size()) + L" characters: " + kForm;
        return false;
    }
    out.m_value = text;
    error.clear();
    return true;
}

const std::wstring& DatabaseName::Value() const
{
    return m_value;
}

std::wstring DatabaseName::QuotedIdentifier() const
{
    return L"\"" + m_value + L"\"";
}

AdoConnection::AdoConnection() = default;
AdoConnection::AdoConnection(AdoConnection&& other) noexcept = default;
AdoConnection& AdoConnection::operator=(AdoConnection&& other) noexcept = default;

AdoConnection::~AdoConnection()
{
    Close();
}

bool AdoConnection::IsOpen() const
{
    if (!impl || impl->connection == nullptr)
    {
        return false;
    }
    try
    {
        return (impl->connection->State & adStateOpen) != 0;
    }
    catch (const _com_error&)
    {
        return false;
    }
}

void AdoConnection::Close()
{
    if (impl && impl->connection != nullptr)
    {
        try
        {
            if ((impl->connection->State & adStateOpen) != 0)
            {
                impl->connection->Close();
            }
        }
        catch (const _com_error&)
        {
        }
        impl->connection = nullptr;
    }
}

std::wstring AdoConnectionFactory::BuildConnectionString(const ConnectionSettings& settings, const DatabaseName& database)
{
    return Build(settings, database, settings.password);
}

std::wstring AdoConnectionFactory::BuildRedactedConnectionString(const ConnectionSettings& settings, const DatabaseName& database)
{
    return Build(settings, database, L"***", false);
}

AdoOpenResult AdoConnectionFactory::Open(const ConnectionSettings& settings, const DatabaseName& database)
{
    AdoOpenResult result;
    // A default-constructed name never passed TryCreate; psqlODBC would open the role's default database.
    if (database.Value().empty())
    {
        DatabaseName unused;
        DatabaseName::TryCreate(database.Value(), unused, result.error.message);
        result.error.kind = ErrorKind::Other;
        return result;
    }
    _ConnectionPtr connection;
    try
    {
        const HRESULT created = connection.CreateInstance(__uuidof(Connection));
        if (FAILED(created))
        {
            result.error = MapAdoFailure(created, L"", L"ADO Connection could not be created", settings);
            return result;
        }
        connection->ConnectionTimeout = static_cast<long>(settings.connectTimeoutSeconds);
        connection->Open(_bstr_t(BuildConnectionString(settings, database).c_str()), _bstr_t(L""), _bstr_t(L""), adConnectUnspecified);
        result.connection.impl.reset(new AdoConnection::Impl());
        result.connection.impl->connection = connection;
        result.connection.impl->context = settings;
        result.connection.impl->context.password.clear();
        result.ok = true;
    }
    catch (const _com_error& comError)
    {
        result.error = FromComError(comError, connection, settings);
        try
        {
            if (connection != nullptr && (connection->State & adStateOpen) != 0)
            {
                connection->Close();
            }
        }
        catch (const _com_error&)
        {
        }
    }
    catch (...)
    {
        result.error = MapAdoFailure(E_FAIL, L"", L"unexpected failure while opening the connection", settings);
    }
    return result;
}

bool ReadProofRowCanonical(AdoConnection& connection, std::wstring& line, AdoError& error)
{
    line.clear();
    error = AdoError();
    if (!connection.IsOpen())
    {
        error = ReadFailure(L"the connection is not open");
        return false;
    }

    const _ConnectionPtr ado = connection.impl->connection;
    _RecordsetPtr records;
    try
    {
        _CommandPtr command;
        const HRESULT created = command.CreateInstance(__uuidof(Command));
        if (FAILED(created))
        {
            _com_issue_error(created);
        }
        command->ActiveConnection = ado;
        command->CommandType = adCmdText;
        command->CommandText = L"select id, label, amount, created from public.proof_row where id = ?";
        command->Parameters->Append(command->CreateParameter(L"id", adInteger, adParamInput, 0, _variant_t(1L)));
        records = command->Execute(nullptr, nullptr, adCmdText);

        if (records->adoEOF)
        {
            error = ReadFailure(L"the proof row is missing; run db/proof/Initialize-ProofDb.ps1");
        }
        else
        {
            const _variant_t id = FieldValue(records, 0);
            const _variant_t label = FieldValue(records, 1);
            const _variant_t amount = FieldValue(records, 2);
            const _variant_t date = FieldValue(records, 3);
            if (id.vt != VT_I4 || label.vt != VT_BSTR || amount.vt != VT_DECIMAL || date.vt != VT_DATE)
            {
                error = ReadFailure(L"a column has an unexpected type");
            }
            else
            {
                line = FormatCanonicalProofRow(id.lVal, std::wstring(label.bstrVal, SysStringLen(label.bstrVal)), amount.decVal, date.date);
                if (line.empty())
                {
                    error = ReadFailure(L"the amount does not have two decimals or the date is out of range");
                }
            }
        }
    }
    catch (const _com_error& comError)
    {
        error = FromComError(comError, ado, connection.impl->context);
    }
    catch (...)
    {
        error = ReadFailure(L"unexpected failure");
    }

    try
    {
        if (records != nullptr && (records->State & adStateOpen) != 0)
        {
            records->Close();
        }
    }
    catch (const _com_error&)
    {
    }
    return !line.empty();
}

// Returns an empty string for an amount that is not numeric(12,2) with scale 2, or a date outside years 1 to 9999.
std::wstring FormatCanonicalProofRow(int id, const std::wstring& label, const DECIMAL& amount, DATE created)
{
    SYSTEMTIME date = {};
    if (amount.scale != 2 || amount.Hi32 != 0 || !CalendarDate(created, date))
    {
        return std::wstring();
    }

    const unsigned long long hundredths = amount.Lo64;
    const bool negative = amount.sign == DECIMAL_NEG && hundredths != 0;
    wchar_t money[32] = {};
    swprintf_s(money, L"%ls%llu.%02llu", negative ? L"-" : L"", hundredths / 100, hundredths % 100);
    wchar_t day[16] = {};
    swprintf_s(day, L"%04u-%02u-%02u", date.wYear, date.wMonth, date.wDay);
    return L"WSA-PROOF|" + std::to_wstring(id) + L"|" + label + L"|" + money + L"|" + day;
}

}
}
