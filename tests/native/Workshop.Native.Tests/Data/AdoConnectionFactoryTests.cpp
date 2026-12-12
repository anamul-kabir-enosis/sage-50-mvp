#include "pch.h"

#include <objbase.h>

#include "../../../../src/native/Workshop.NativeData/AdoConnectionFactory.h"
#include "ServerGate.h"

using namespace Microsoft::VisualStudio::CppUnitTestFramework;
using wsa::nativedata::AdoConnectionFactory;
using wsa::nativedata::ConnectionSettings;
using wsa::nativedata::DatabaseName;

namespace Workshop
{
namespace Native
{
namespace Data
{

TEST_CLASS(AdoConnectionFactoryTests)
{
public:
    BEGIN_TEST_METHOD_ATTRIBUTE(BuildConnectionString_WsaCatalog_TargetsWsaCatalog)
        TEST_METHOD_ATTRIBUTE(L"TestCategory", L"Unit")
        TEST_METHOD_ATTRIBUTE(L"Scenario", L"US4-AC1")
    END_TEST_METHOD_ATTRIBUTE()
    TEST_METHOD(BuildConnectionString_WsaCatalog_TargetsWsaCatalog)
    {
        DatabaseName name;
        std::wstring error;
        DatabaseName::TryCreate(L"wsa_catalog", name, error);
        ConnectionSettings settings;
        settings.role = L"workshop_app";
        settings.password = L"x";

        const std::wstring text = AdoConnectionFactory::BuildConnectionString(settings, name);

        Assert::IsTrue(text.find(L"Database=wsa_catalog;") != std::wstring::npos, L"RED: connection string must target wsa_catalog");
        Assert::IsTrue(text.find(L"Driver={PostgreSQL Unicode(x86)};") != std::wstring::npos, L"RED: connection string must name the x86 driver");
        // psqlODBC hands braces on Uid to libpq as part of the role name, so a plain role is sent unbraced.
        Assert::IsTrue(text.find(L"Uid=workshop_app;") != std::wstring::npos, L"RED: connection string must carry the role");

        settings.role = L"a;Server=other";
        const std::wstring guarded = AdoConnectionFactory::BuildConnectionString(settings, name);
        Assert::IsTrue(guarded.find(L"Uid={a;Server=other};") != std::wstring::npos, L"RED: a role with a separator must stay quoted");
    }

    BEGIN_TEST_METHOD_ATTRIBUTE(BuildConnectionString_HostWithSeparator_IsQuoted)
        TEST_METHOD_ATTRIBUTE(L"TestCategory", L"Unit")
        TEST_METHOD_ATTRIBUTE(L"Scenario", L"US4-AC4")
    END_TEST_METHOD_ATTRIBUTE()
    TEST_METHOD(BuildConnectionString_HostWithSeparator_IsQuoted)
    {
        DatabaseName name;
        std::wstring error;
        DatabaseName::TryCreate(L"wsa_catalog", name, error);
        ConnectionSettings settings;
        settings.role = L"workshop_app";
        settings.password = L"x";

        settings.host = L"::1";
        const std::wstring plain = AdoConnectionFactory::BuildConnectionString(settings, name);
        Assert::IsTrue(plain.find(L"Server=::1;") != std::wstring::npos, L"RED: a plain host is sent unbraced");

        settings.host = L"a;Database=other";
        const std::wstring guarded = AdoConnectionFactory::BuildConnectionString(settings, name);
        Assert::IsTrue(guarded.find(L"Server={a;Database=other};") != std::wstring::npos, L"RED: a host with a separator must be quoted");
        const std::wstring redacted = AdoConnectionFactory::BuildRedactedConnectionString(settings, name);
        Assert::IsTrue(redacted.find(L"Server={a;Database=other};") != std::wstring::npos, L"RED: the redacted form must quote the host too");
    }

    BEGIN_TEST_METHOD_ATTRIBUTE(Open_DefaultDatabaseName_IsRejectedBeforeConnecting)
        TEST_METHOD_ATTRIBUTE(L"TestCategory", L"Unit")
        TEST_METHOD_ATTRIBUTE(L"Scenario", L"US4-AC3")
    END_TEST_METHOD_ATTRIBUTE()
    TEST_METHOD(Open_DefaultDatabaseName_IsRejectedBeforeConnecting)
    {
        ConnectionSettings settings;
        settings.role = L"workshop_app";
        settings.password = L"x";
        // An unregistered driver: no server is reached even if the name is not checked.
        settings.driverName = L"WSA Missing Driver (x86)";
        const HRESULT init = CoInitializeEx(nullptr, COINIT_APARTMENTTHREADED);

        const auto result = AdoConnectionFactory::Open(settings, DatabaseName());

        if (SUCCEEDED(init))
        {
            CoUninitialize();
        }
        Assert::IsFalse(result.ok);
        Assert::IsTrue(result.error.kind == wsa::nativedata::ErrorKind::Other, L"RED: a name that was never validated must be rejected");
        Assert::IsTrue(result.error.message.find(L"Database name is empty") != std::wstring::npos, L"RED: the message must say the name is empty");
        Assert::IsTrue(result.error.message.find(L"a-z") != std::wstring::npos, L"RED: the message must state the allowed form");
    }

    // Throw-away values only: the wrong password is random, the closed port is TCP 1.
    static ConnectionSettings Throwaway()
    {
        ConnectionSettings settings;
        settings.role = L"workshop_app";
        settings.password = L"wrong-7c1f4e2a9b";
        wchar_t buffer[64] = {};
        if (GetEnvironmentVariableW(L"WSA_PG_HOST", buffer, 64) > 0)
        {
            settings.host = buffer;
        }
        if (GetEnvironmentVariableW(L"WSA_PG_PORT", buffer, 64) > 0)
        {
            settings.port = static_cast<unsigned>(_wtoi(buffer));
        }
        return settings;
    }

    // TCP port 1 (tcpmux) is not served on a developer machine; connecting to it is refused.
    static unsigned ClosedPort()
    {
        return 1;
    }

    static wsa::nativedata::AdoOpenResult OpenCatalog(const ConnectionSettings& settings)
    {
        return OpenDatabase(settings, L"wsa_catalog");
    }

    static wsa::nativedata::AdoOpenResult OpenDatabase(const ConnectionSettings& settings, const wchar_t* database)
    {
        DatabaseName name;
        std::wstring error;
        DatabaseName::TryCreate(database, name, error);
        const HRESULT init = CoInitializeEx(nullptr, COINIT_APARTMENTTHREADED);
        wsa::nativedata::AdoOpenResult result = AdoConnectionFactory::Open(settings, name);
        result.connection.Close();
        if (SUCCEEDED(init))
        {
            CoUninitialize();
        }
        return result;
    }

    BEGIN_TEST_METHOD_ATTRIBUTE(Open_UnregisteredDriver_IsDriverMissingNamingDriver)
        TEST_METHOD_ATTRIBUTE(L"TestCategory", L"Integration")
        TEST_METHOD_ATTRIBUTE(L"Scenario", L"US3-AC1")
    END_TEST_METHOD_ATTRIBUTE()
    TEST_METHOD(Open_UnregisteredDriver_IsDriverMissingNamingDriver)
    {
        ConnectionSettings settings = Throwaway();
        settings.driverName = L"WSA Missing Driver (x86)";

        const auto result = OpenCatalog(settings);

        Assert::IsFalse(result.ok);
        Assert::IsTrue(result.error.kind == wsa::nativedata::ErrorKind::DriverMissing, L"RED: unregistered driver must be DriverMissing");
        Assert::IsTrue(result.error.message.find(L"WSA Missing Driver (x86)") != std::wstring::npos, L"RED: message must name the driver");
    }

    BEGIN_TEST_METHOD_ATTRIBUTE(Open_WrongPassword_IsAuthFailedNamingRoleWithoutPassword)
        TEST_METHOD_ATTRIBUTE(L"TestCategory", L"Integration")
        TEST_METHOD_ATTRIBUTE(L"Scenario", L"US3-AC2")
    END_TEST_METHOD_ATTRIBUTE()
    TEST_METHOD(Open_WrongPassword_IsAuthFailedNamingRoleWithoutPassword)
    {
        if (SkipWithoutPassword(L"WSA_APP_PASSWORD"))
        {
            return;
        }

        const ConnectionSettings settings = Throwaway();

        const auto result = OpenCatalog(settings);

        Assert::IsFalse(result.ok);
        Assert::IsTrue(result.error.kind == wsa::nativedata::ErrorKind::AuthFailed, L"RED: wrong password must be AuthFailed");
        Assert::IsTrue(result.error.message.find(L"\"workshop_app\"") != std::wstring::npos, L"RED: message must name the role");
        Assert::IsTrue(result.error.message.find(settings.password) == std::wstring::npos, L"RED: message must not contain the password");
    }

    BEGIN_TEST_METHOD_ATTRIBUTE(Open_ClosedPort_IsDbUnavailableNamingHostAndPort)
        TEST_METHOD_ATTRIBUTE(L"TestCategory", L"Integration")
        TEST_METHOD_ATTRIBUTE(L"Scenario", L"US3-AC3")
    END_TEST_METHOD_ATTRIBUTE()
    TEST_METHOD(Open_ClosedPort_IsDbUnavailableNamingHostAndPort)
    {
        if (SkipWithoutPassword(L"WSA_APP_PASSWORD"))
        {
            return;
        }

        ConnectionSettings settings = Throwaway();
        settings.port = ClosedPort();

        const auto result = OpenCatalog(settings);

        const std::wstring hostPort = settings.host + L":" + std::to_wstring(settings.port);
        Assert::IsFalse(result.ok);
        Assert::IsTrue(result.error.kind == wsa::nativedata::ErrorKind::DbUnavailable, L"RED: closed port must be DbUnavailable");
        Assert::IsTrue(result.error.message.find(hostPort) != std::wstring::npos, L"RED: message must name host and port");
    }

    // The server checks the password before the database, so this needs the real application password.
    BEGIN_TEST_METHOD_ATTRIBUTE(Open_MissingDatabase_IsOther)
        TEST_METHOD_ATTRIBUTE(L"TestCategory", L"Integration")
        TEST_METHOD_ATTRIBUTE(L"Scenario", L"US3-AC4")
    END_TEST_METHOD_ATTRIBUTE()
    TEST_METHOD(Open_MissingDatabase_IsOther)
    {
        if (SkipWithoutPassword(L"WSA_APP_PASSWORD"))
        {
            return;
        }

        ConnectionSettings settings = Throwaway();
        wchar_t password[256] = {};
        const DWORD length = GetEnvironmentVariableW(L"WSA_APP_PASSWORD", password, 256);
        Assert::IsTrue(length > 0 && length < 256, L"WSA_APP_PASSWORD must be set");
        settings.password = password;

        const auto result = OpenDatabase(settings, L"wsa_test_wsa05_never_created");

        Assert::IsFalse(result.ok);
        Assert::IsTrue(result.error.kind == wsa::nativedata::ErrorKind::Other, L"RED: a missing database must be Other");
        Assert::IsTrue(result.error.message.find(L"wsa_test_wsa05_never_created") != std::wstring::npos, L"RED: message must name the database");
        Assert::IsTrue(result.error.message.find(settings.password) == std::wstring::npos, L"RED: message must not contain the password");
    }

    BEGIN_TEST_METHOD_ATTRIBUTE(Open_ThreeProvokedFailures_HaveDistinctKindsAndMessages)
        TEST_METHOD_ATTRIBUTE(L"TestCategory", L"Integration")
        TEST_METHOD_ATTRIBUTE(L"Scenario", L"US3-AC4")
    END_TEST_METHOD_ATTRIBUTE()
    TEST_METHOD(Open_ThreeProvokedFailures_HaveDistinctKindsAndMessages)
    {
        if (SkipWithoutPassword(L"WSA_APP_PASSWORD"))
        {
            return;
        }

        ConnectionSettings missing = Throwaway();
        missing.driverName = L"WSA Missing Driver (x86)";
        ConnectionSettings closed = Throwaway();
        closed.port = ClosedPort();

        const auto driver = OpenCatalog(missing);
        const auto auth = OpenCatalog(Throwaway());
        const auto down = OpenCatalog(closed);

        Assert::IsTrue(driver.error.kind != auth.error.kind && auth.error.kind != down.error.kind && driver.error.kind != down.error.kind, L"RED: kinds must differ");
        Assert::IsTrue(driver.error.message != auth.error.message && auth.error.message != down.error.message && driver.error.message != down.error.message, L"RED: messages must differ");
    }
};

}
}
}
