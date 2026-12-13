#pragma once

#include <windows.h>
#include <comdef.h>
#include <objbase.h>
#include <algorithm>
#include <cwchar>
#include <fstream>
#include <initializer_list>
#include <string>
#include <utility>
#include <vector>

#include "../../src/native/Workshop.NativeData/AdoConnectionFactory.h"

namespace wsa
{
namespace testing
{

inline std::wstring EnvironmentValue(const wchar_t* name)
{
    wchar_t buffer[1024] = {};
    const DWORD length = GetEnvironmentVariableW(name, buffer, 1024);
    return length > 0 && length < 1024 ? std::wstring(buffer, length) : std::wstring();
}

// Same names and answers as tests/Fixtures/PgTestDatabase/DropPolicy.cs.
class DropPolicy
{
public:
    static bool IsDroppable(const std::wstring& name)
    {
        wsa::nativedata::DatabaseName parsed;
        std::wstring error;
        if (!wsa::nativedata::DatabaseName::TryCreate(name, parsed, error) || name == EnvironmentValue(L"WSA_CATALOG_DB"))
        {
            return false;
        }
        return name.rfind(L"wsa_test_", 0) == 0 || name.rfind(L"wsa_c_", 0) == 0;
    }

    static std::wstring RefusalMessage(const std::wstring& name)
    {
        return L"Refusing to drop database \"" + name + L"\": only throw-away databases whose names start with " +
               L"wsa_test_ or wsa_c_ may be dropped, never the configured catalog.";
    }
};

class TestDbStatements
{
public:
    static std::wstring CreateDatabase(const wsa::nativedata::DatabaseName& name)
    {
        return L"CREATE DATABASE " + name.QuotedIdentifier();
    }

    static std::wstring DropDatabase(const wsa::nativedata::DatabaseName& name)
    {
        return L"DROP DATABASE " + name.QuotedIdentifier();
    }
};

namespace detail
{

struct AdoFailure
{
    std::wstring text;
};

// Late-bound ADO call: the #import of ADO stays inside Workshop.NativeData.
inline _variant_t Invoke(IDispatch* target, const wchar_t* member, WORD kind, std::initializer_list<_variant_t> arguments = {})
{
    LPOLESTR memberName = const_cast<LPOLESTR>(member);
    DISPID id = 0;
    if (FAILED(target->GetIDsOfNames(IID_NULL, &memberName, 1, LOCALE_USER_DEFAULT, &id)))
    {
        throw AdoFailure{std::wstring(L"ADO has no member ") + member};
    }

    std::vector<_variant_t> reversed(arguments);
    std::reverse(reversed.begin(), reversed.end());
    DISPID put = DISPID_PROPERTYPUT;
    const bool isPut = (kind & (DISPATCH_PROPERTYPUT | DISPATCH_PROPERTYPUTREF)) != 0;
    DISPPARAMS parameters = {reversed.empty() ? nullptr : reversed.data(), isPut ? &put : nullptr,
                             static_cast<UINT>(reversed.size()), isPut ? 1U : 0U};

    _variant_t result;
    EXCEPINFO exception = {};
    const HRESULT hr = target->Invoke(id, IID_NULL, LOCALE_USER_DEFAULT, kind, &parameters, &result, &exception, nullptr);
    if (FAILED(hr))
    {
        wchar_t code[16] = {};
        swprintf_s(code, L"0x%08lX", static_cast<unsigned long>(exception.scode != 0 ? exception.scode : hr));
        std::wstring text = std::wstring(member) + L" failed (" + code + L")";
        if (exception.bstrDescription != nullptr)
        {
            text += std::wstring(L": ") + exception.bstrDescription;
        }
        SysFreeString(exception.bstrSource);
        SysFreeString(exception.bstrDescription);
        SysFreeString(exception.bstrHelpFile);
        throw AdoFailure{text};
    }
    return result;
}

// One connection to the maintenance database "postgres"; the calling thread is COM-initialised.
class MaintenanceSession
{
public:
    explicit MaintenanceSession(const wsa::nativedata::ConnectionSettings& settings)
    {
        wsa::nativedata::DatabaseName maintenance;
        std::wstring error;
        wsa::nativedata::DatabaseName::TryCreate(L"postgres", maintenance, error);
        if (FAILED(m_connection.CreateInstance(L"ADODB.Connection")))
        {
            throw AdoFailure{L"ADO Connection could not be created"};
        }
        Invoke(m_connection, L"ConnectionTimeout", DISPATCH_PROPERTYPUT, {static_cast<long>(settings.connectTimeoutSeconds)});
        const std::wstring text = wsa::nativedata::AdoConnectionFactory::BuildConnectionString(settings, maintenance);
        Invoke(m_connection, L"Open", DISPATCH_METHOD, {text.c_str()});
    }

    MaintenanceSession(const MaintenanceSession&) = delete;
    MaintenanceSession& operator=(const MaintenanceSession&) = delete;

    ~MaintenanceSession()
    {
        try
        {
            Invoke(m_connection, L"Close", DISPATCH_METHOD);
        }
        catch (const AdoFailure&)
        {
        }
    }

    // Statements run outside any transaction, as CREATE and DROP DATABASE require.
    void Execute(const std::wstring& statement)
    {
        Invoke(m_connection, L"Execute", DISPATCH_METHOD, {statement.c_str()});
    }

    // Runs a query whose only parameter is a database name; true when a row came back.
    bool HasRow(const wchar_t* sql, const std::wstring& databaseName)
    {
        const long kVarWChar = 202;
        const long kParamInput = 1;
        IDispatchPtr command;
        if (FAILED(command.CreateInstance(L"ADODB.Command")))
        {
            throw AdoFailure{L"ADO Command could not be created"};
        }
        Invoke(command, L"ActiveConnection", DISPATCH_PROPERTYPUTREF, {m_connection.GetInterfacePtr()});
        Invoke(command, L"CommandText", DISPATCH_PROPERTYPUT, {sql});
        const _variant_t parameter = Invoke(command, L"CreateParameter", DISPATCH_METHOD,
                                            {L"name", kVarWChar, kParamInput, static_cast<long>(databaseName.size() + 1), databaseName.c_str()});
        const _variant_t parameters = Invoke(command, L"Parameters", DISPATCH_PROPERTYGET);
        Invoke(parameters.pdispVal, L"Append", DISPATCH_METHOD, {parameter});
        const _variant_t records = Invoke(command, L"Execute", DISPATCH_METHOD);
        const bool found = !static_cast<bool>(Invoke(records.pdispVal, L"EOF", DISPATCH_PROPERTYGET));
        Invoke(records.pdispVal, L"Close", DISPATCH_METHOD);
        return found;
    }

private:
    IDispatchPtr m_connection;
};

}

// A throw-away database that is dropped by Destroy or on destruction. The calling thread is COM-initialised.
class TestDb
{
public:
    TestDb() = default;
    TestDb(const TestDb&) = delete;
    TestDb& operator=(const TestDb&) = delete;

    ~TestDb()
    {
        std::wstring ignored;
        Destroy(ignored);
    }

    static bool Create(const wsa::nativedata::ConnectionSettings& provisioner, TestDb& database, std::wstring& error)
    {
        std::wstring prefix = EnvironmentValue(L"WSA_TEST_DB_PREFIX");
        if (prefix.empty())
        {
            prefix = L"wsa_test_";
        }
        GUID guid = {};
        if (!database.m_name.empty() || FAILED(CoCreateGuid(&guid)))
        {
            error = L"The fixture already holds a database or no name could be generated.";
            return false;
        }
        wchar_t suffix[9] = {};
        swprintf_s(suffix, L"%08lx", guid.Data1);

        wsa::nativedata::DatabaseName name;
        if (!wsa::nativedata::DatabaseName::TryCreate(prefix + suffix, name, error))
        {
            return false;
        }
        // A database that could not be dropped again is never created.
        if (name.Value().rfind(L"wsa_test_", 0) != 0 || !DropPolicy::IsDroppable(name.Value()))
        {
            error = L"The test database prefix must start with wsa_test_.";
            return false;
        }
        if (!Run(provisioner, error, [&](detail::MaintenanceSession& session) { session.Execute(TestDbStatements::CreateDatabase(name)); }))
        {
            return false;
        }
        database.m_provisioner = provisioner;
        database.m_name = name.Value();
        return true;
    }

    static bool Drop(const wsa::nativedata::ConnectionSettings& provisioner, const wsa::nativedata::DatabaseName& name, std::wstring& error)
    {
        if (!DropPolicy::IsDroppable(name.Value()))
        {
            error = DropPolicy::RefusalMessage(name.Value());
            return false;
        }
        return Run(provisioner, error, [&](detail::MaintenanceSession& session) {
            if (!session.HasRow(L"select 1 from pg_database where datname = ?", name.Value()))
            {
                return;
            }
            session.HasRow(L"select pg_terminate_backend(pid) from pg_stat_activity "
                           L"where datname = ? and usename = current_user and pid <> pg_backend_pid()",
                           name.Value());
            session.Execute(TestDbStatements::DropDatabase(name));
        });
    }

    static bool Exists(const wsa::nativedata::ConnectionSettings& provisioner, const std::wstring& name, bool& exists, std::wstring& error)
    {
        return Run(provisioner, error, [&](detail::MaintenanceSession& session) {
            exists = session.HasRow(L"select 1 from pg_database where datname = ?", name);
        });
    }

    bool Destroy(std::wstring& error)
    {
        if (m_name.empty())
        {
            return true;
        }
        wsa::nativedata::DatabaseName name;
        if (!wsa::nativedata::DatabaseName::TryCreate(m_name, name, error) || !Drop(m_provisioner, name, error))
        {
            return false;
        }
        m_name.clear();
        return true;
    }

    const std::wstring& Name() const
    {
        return m_name;
    }

private:
    template <class Action>
    static bool Run(const wsa::nativedata::ConnectionSettings& settings, std::wstring& error, Action action)
    {
        try
        {
            detail::MaintenanceSession session(settings);
            action(session);
            error.clear();
            return true;
        }
        catch (const detail::AdoFailure& failure)
        {
            error = wsa::nativedata::Redact(failure.text, settings.password);
        }
        catch (const _com_error& comError)
        {
            error = wsa::nativedata::Redact(comError.ErrorMessage(), settings.password);
        }
        return false;
    }

    wsa::nativedata::ConnectionSettings m_provisioner;
    std::wstring m_name;
};

// Loads tests/Fixtures/DropPolicyCases.txt by walking up from the module directory to the repository root.
inline std::vector<std::pair<std::wstring, bool>> LoadDropPolicyCases()
{
    std::vector<std::pair<std::wstring, bool>> cases;
    wchar_t module[MAX_PATH] = {};
    HMODULE self = nullptr;
    GetModuleHandleExW(GET_MODULE_HANDLE_EX_FLAG_FROM_ADDRESS | GET_MODULE_HANDLE_EX_FLAG_UNCHANGED_REFCOUNT,
                       reinterpret_cast<LPCWSTR>(&LoadDropPolicyCases), &self);
    GetModuleFileNameW(self, module, MAX_PATH);
    std::wstring dir(module);
    for (int depth = 0; depth < 8; ++depth)
    {
        const size_t slash = dir.find_last_of(L"\\/");
        if (slash == std::wstring::npos)
        {
            break;
        }
        dir.resize(slash);
        std::ifstream file(dir + L"\\tests\\Fixtures\\DropPolicyCases.txt");
        if (!file)
        {
            continue;
        }
        std::string line;
        while (std::getline(file, line))
        {
            if (!line.empty() && line.back() == '\r')
            {
                line.pop_back();
            }
            const size_t tab = line.find('\t');
            if (line.empty() || line[0] == '#' || tab == std::string::npos)
            {
                continue;
            }
            const std::string name = line.substr(0, tab);
            cases.emplace_back(std::wstring(name.begin(), name.end()), line.substr(tab + 1) == "true");
        }
        break;
    }
    return cases;
}

}
}
