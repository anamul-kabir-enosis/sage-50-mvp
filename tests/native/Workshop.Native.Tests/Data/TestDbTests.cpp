#include "pch.h"

#include <objbase.h>

#include "TestDb.h"
#include "ServerGate.h"

using namespace Microsoft::VisualStudio::CppUnitTestFramework;
using wsa::nativedata::ConnectionSettings;
using wsa::testing::TestDb;

namespace Workshop
{
namespace Native
{
namespace Data
{

TEST_CLASS(TestDbTests)
{
public:
    static std::wstring Variable(const wchar_t* name)
    {
        wchar_t buffer[1024] = {};
        const DWORD length = GetEnvironmentVariableW(name, buffer, 1024);
        return length > 0 && length < 1024 ? std::wstring(buffer, length) : std::wstring();
    }

    static ConnectionSettings Provisioner()
    {
        ConnectionSettings settings;
        settings.role = L"workshop_provisioner";
        settings.password = Variable(L"WSA_PROVISIONER_PASSWORD");
        Assert::IsFalse(settings.password.empty(), L"WSA_PROVISIONER_PASSWORD must be set for the fixture test");
        const std::wstring host = Variable(L"WSA_PG_HOST");
        if (!host.empty())
        {
            settings.host = host;
        }
        const std::wstring port = Variable(L"WSA_PG_PORT");
        if (!port.empty())
        {
            settings.port = static_cast<unsigned>(_wtoi(port.c_str()));
        }
        return settings;
    }

    BEGIN_TEST_METHOD_ATTRIBUTE(Create_ThenDestroy_DatabaseExistsWithGuidNameThenIsGone)
        TEST_METHOD_ATTRIBUTE(L"TestCategory", L"Integration")
        TEST_METHOD_ATTRIBUTE(L"Scenario", L"US5-AC1")
    END_TEST_METHOD_ATTRIBUTE()
    TEST_METHOD(Create_ThenDestroy_DatabaseExistsWithGuidNameThenIsGone)
    {
        if (SkipWithoutPassword(L"WSA_PROVISIONER_PASSWORD"))
        {
            return;
        }

        const ConnectionSettings provisioner = Provisioner();
        std::wstring prefix = Variable(L"WSA_TEST_DB_PREFIX");
        if (prefix.empty())
        {
            prefix = L"wsa_test_";
        }
        const HRESULT init = CoInitializeEx(nullptr, COINIT_APARTMENTTHREADED);

        std::wstring failure;
        {
            TestDb database;
            std::wstring error;
            bool present = false;
            if (!TestDb::Create(provisioner, database, error))
            {
                failure = L"RED: create failed: " + error;
            }
            else
            {
                const std::wstring name = database.Name();
                const bool shaped = name.size() == prefix.size() + 8 && name.compare(0, prefix.size(), prefix) == 0 &&
                                    name.find_first_not_of(L"0123456789abcdef", prefix.size()) == std::wstring::npos;
                if (!shaped)
                {
                    failure = L"RED: unexpected database name " + name;
                }
                else if (!TestDb::Exists(provisioner, name, present, error) || !present)
                {
                    failure = L"RED: the database must exist while the test runs: " + error;
                }
                else if (!database.Destroy(error))
                {
                    failure = L"RED: destroy failed: " + error;
                }
                else if (!TestDb::Exists(provisioner, name, present, error) || present)
                {
                    failure = L"RED: the database must be gone after destroy: " + error;
                }
            }
        }
        if (SUCCEEDED(init))
        {
            CoUninitialize();
        }

        Assert::IsTrue(failure.empty(), failure.c_str());
    }
};

}
}
}
