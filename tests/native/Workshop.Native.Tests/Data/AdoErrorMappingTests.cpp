#include "pch.h"

#include "../../../../src/native/Workshop.NativeData/AdoConnectionFactory.h"
#include "../../../../src/native/Workshop.NativeData/AdoError.h"

using namespace Microsoft::VisualStudio::CppUnitTestFramework;
using wsa::nativedata::AdoConnectionFactory;
using wsa::nativedata::AdoError;
using wsa::nativedata::ConnectionSettings;
using wsa::nativedata::DatabaseName;
using wsa::nativedata::ErrorKind;
using wsa::nativedata::MapAdoFailure;
using wsa::nativedata::Redact;

namespace Workshop
{
namespace Native
{
namespace Data
{

namespace
{

const wchar_t kThrowAway[] = L"zq-throwaway-7731";

ConnectionSettings Settings()
{
    ConnectionSettings settings;
    settings.host = L"dbhost";
    settings.port = 5433;
    settings.role = L"workshop_app";
    settings.password = kThrowAway;
    return settings;
}

bool Contains(const std::wstring& text, const std::wstring& part)
{
    return text.find(part) != std::wstring::npos;
}

}

TEST_CLASS(AdoErrorMappingTests)
{
public:
    BEGIN_TEST_METHOD_ATTRIBUTE(Map_DriverNotFoundDiagnostic_IsDriverMissing)
        TEST_METHOD_ATTRIBUTE(L"TestCategory", L"Unit")
        TEST_METHOD_ATTRIBUTE(L"Scenario", L"US3-AC1")
    END_TEST_METHOD_ATTRIBUTE()
    TEST_METHOD(Map_DriverNotFoundDiagnostic_IsDriverMissing)
    {
        const AdoError error = MapAdoFailure(static_cast<long>(0x80004005), L"IM002",
            L"[Microsoft][ODBC Driver Manager] Data source name not found and no default driver specified", Settings());

        Assert::IsTrue(error.kind == ErrorKind::DriverMissing, L"RED: IM002 must map to DriverMissing");
        Assert::IsTrue(Contains(error.message, L"\"PostgreSQL Unicode(x86)\""), L"RED: message must name the driver");
        Assert::IsTrue(Contains(error.message, L"docs/dependencies.md"), L"RED: message must point to docs/dependencies.md");
    }

    BEGIN_TEST_METHOD_ATTRIBUTE(Map_AuthDiagnostic_IsAuthFailedAndRedactsPassword)
        TEST_METHOD_ATTRIBUTE(L"TestCategory", L"Unit")
        TEST_METHOD_ATTRIBUTE(L"Scenario", L"US3-AC2")
    END_TEST_METHOD_ATTRIBUTE()
    TEST_METHOD(Map_AuthDiagnostic_IsAuthFailedAndRedactsPassword)
    {
        const std::wstring text = std::wstring(L"FATAL: password authentication failed for user \"workshop_app\" Pwd=") + kThrowAway;
        const AdoError error = MapAdoFailure(static_cast<long>(0x80004005), L"28P01", text, Settings());

        Assert::IsTrue(error.kind == ErrorKind::AuthFailed, L"RED: 28P01 must map to AuthFailed");
        Assert::IsTrue(Contains(error.message, L"role \"workshop_app\" on dbhost:5433"), L"RED: message must name role, host and port");
        Assert::IsFalse(Contains(error.message, kThrowAway), L"RED: message must not contain the password");

        const AdoError textOnly = MapAdoFailure(static_cast<long>(0x80004005), L"08001", L"password authentication failed", Settings());
        Assert::IsTrue(textOnly.kind == ErrorKind::AuthFailed, L"RED: authentication text must win over an availability SQLSTATE");
    }

    BEGIN_TEST_METHOD_ATTRIBUTE(Map_ConnectionRefusedDiagnostic_IsDbUnavailable)
        TEST_METHOD_ATTRIBUTE(L"TestCategory", L"Unit")
        TEST_METHOD_ATTRIBUTE(L"Scenario", L"US3-AC3")
    END_TEST_METHOD_ATTRIBUTE()
    TEST_METHOD(Map_ConnectionRefusedDiagnostic_IsDbUnavailable)
    {
        const AdoError error = MapAdoFailure(static_cast<long>(0x80004005), L"08001",
            L"connection to server failed: Connection refused (0x0000274D/10061)", Settings());

        Assert::IsTrue(error.kind == ErrorKind::DbUnavailable, L"RED: 08001 must map to DbUnavailable");
        Assert::IsTrue(Contains(error.message, L"dbhost:5433"), L"RED: message must name host and port");

        Assert::IsTrue(MapAdoFailure(0, L"57P03", L"starting up", Settings()).kind == ErrorKind::DbUnavailable, L"RED: 57P03");
        Assert::IsTrue(MapAdoFailure(0, L"", L"could not connect to server", Settings()).kind == ErrorKind::DbUnavailable, L"RED: text only");
    }

    BEGIN_TEST_METHOD_ATTRIBUTE(Map_ThreeFailureKinds_AreDistinct)
        TEST_METHOD_ATTRIBUTE(L"TestCategory", L"Unit")
        TEST_METHOD_ATTRIBUTE(L"Scenario", L"US3-AC4")
    END_TEST_METHOD_ATTRIBUTE()
    TEST_METHOD(Map_ThreeFailureKinds_AreDistinct)
    {
        const AdoError driver = MapAdoFailure(0, L"IM002", L"Data source name not found", Settings());
        const AdoError auth = MapAdoFailure(0, L"28P01", L"password authentication failed", Settings());
        const AdoError down = MapAdoFailure(0, L"08001", L"Connection refused", Settings());

        Assert::IsTrue(driver.kind != auth.kind && auth.kind != down.kind && driver.kind != down.kind, L"RED: kinds must differ");
        Assert::IsTrue(driver.message != auth.message && auth.message != down.message && driver.message != down.message, L"RED: messages must differ");
    }

    BEGIN_TEST_METHOD_ATTRIBUTE(Map_MissingDatabase3D000_IsOtherNamingStateAndRedacted)
        TEST_METHOD_ATTRIBUTE(L"TestCategory", L"Unit")
        TEST_METHOD_ATTRIBUTE(L"Scenario", L"US3-AC4")
    END_TEST_METHOD_ATTRIBUTE()
    TEST_METHOD(Map_MissingDatabase3D000_IsOtherNamingStateAndRedacted)
    {
        const std::wstring text = std::wstring(L"FATAL: database \"nope\" does not exist; Pwd=") + kThrowAway;
        const AdoError error = MapAdoFailure(static_cast<long>(0x80004005), L"3D000", text, Settings());

        Assert::IsTrue(error.kind == ErrorKind::Other, L"RED: 3D000 must map to Other");
        Assert::IsTrue(Contains(error.message, L"Database error 3D000:"), L"RED: message must name the SQLSTATE");
        Assert::IsFalse(Contains(error.message, kThrowAway), L"RED: message must not contain the password");

        const AdoError noState = MapAdoFailure(static_cast<long>(0x80004005), L"", L"something odd", Settings());
        Assert::IsTrue(noState.kind == ErrorKind::Other, L"RED: unknown failure is Other");
        Assert::IsTrue(Contains(noState.message, L"Database error 0x80004005:"), L"RED: message must carry the hresult in hex");
    }

    BEGIN_TEST_METHOD_ATTRIBUTE(Map_MissingDatabaseReportedAs08001_IsOther)
        TEST_METHOD_ATTRIBUTE(L"TestCategory", L"Unit")
        TEST_METHOD_ATTRIBUTE(L"Scenario", L"US3-AC4")
    END_TEST_METHOD_ATTRIBUTE()
    TEST_METHOD(Map_MissingDatabaseReportedAs08001_IsOther)
    {
        const std::wstring text = L"connection to server at \"localhost\" (::1), port 5432 failed: FATAL:  database \"nope\" does not exist";
        const AdoError error = MapAdoFailure(static_cast<long>(0x80004005), L"08001", text, Settings());

        Assert::IsTrue(error.kind == ErrorKind::Other, L"RED: a missing database reported as 08001 must map to Other");
        Assert::IsTrue(Contains(error.message, L"nope"), L"RED: message must name the database");
    }

    BEGIN_TEST_METHOD_ATTRIBUTE(Redact_PasswordLiteralAndPwdValues_AreMasked)
        TEST_METHOD_ATTRIBUTE(L"TestCategory", L"Unit")
        TEST_METHOD_ATTRIBUTE(L"Scenario", L"US3-AC2")
    END_TEST_METHOD_ATTRIBUTE()
    TEST_METHOD(Redact_PasswordLiteralAndPwdValues_AreMasked)
    {
        Assert::AreEqual(std::wstring(L"a *** b"), Redact(std::wstring(L"a ") + kThrowAway + L" b", kThrowAway));
        const std::wstring masked = Redact(L"Uid={u};Pwd={se}}cret};Database={d};", L"");
        Assert::IsFalse(Contains(masked, L"cret"), L"RED: braced Pwd value must be masked");
        Assert::IsTrue(Contains(masked, L"Database={d};"), L"RED: other values must stay");
        Assert::AreEqual(std::wstring(L"keep"), Redact(L"keep", L""));
    }

    BEGIN_TEST_METHOD_ATTRIBUTE(BuildRedactedConnectionString_MasksPassword)
        TEST_METHOD_ATTRIBUTE(L"TestCategory", L"Unit")
        TEST_METHOD_ATTRIBUTE(L"Scenario", L"US3-AC2")
    END_TEST_METHOD_ATTRIBUTE()
    TEST_METHOD(BuildRedactedConnectionString_MasksPassword)
    {
        DatabaseName name;
        std::wstring error;
        DatabaseName::TryCreate(L"wsa_catalog", name, error);

        const std::wstring text = AdoConnectionFactory::BuildRedactedConnectionString(Settings(), name);

        Assert::IsTrue(Contains(text, L";Pwd=***;"), L"RED: redacted string must use the contract form Pwd=***");
        Assert::IsFalse(Contains(text, kThrowAway), L"RED: redacted string must not contain the password");
    }
};

}
}
}
