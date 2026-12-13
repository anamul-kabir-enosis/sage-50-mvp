#include "pch.h"

#include <objbase.h>
#include <cstdio>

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

// Reads the shared wsa_proof row. NativeProofExport is also run in a child process by the managed self-test.
TEST_CLASS(NativeProofExportTests)
{
public:
    static std::wstring Variable(const wchar_t* name)
    {
        wchar_t buffer[1024] = {};
        const DWORD length = GetEnvironmentVariableW(name, buffer, 1024);
        return length > 0 && length < 1024 ? std::wstring(buffer, length) : std::wstring();
    }

    static ConnectionSettings App()
    {
        ConnectionSettings settings;
        settings.role = L"workshop_app";
        settings.password = Variable(L"WSA_APP_PASSWORD");
        Assert::IsFalse(settings.password.empty(), L"WSA_APP_PASSWORD must be set for the proof read");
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

    static std::wstring ReadLine(const ConnectionSettings& settings)
    {
        DatabaseName name;
        std::wstring nameError;
        DatabaseName::TryCreate(L"wsa_proof", name, nameError);
        const HRESULT init = CoInitializeEx(nullptr, COINIT_APARTMENTTHREADED);
        std::wstring line;
        std::wstring failure;
        {
            wsa::nativedata::AdoOpenResult result = AdoConnectionFactory::Open(settings, name);
            if (!result.ok)
            {
                failure = L"RED: open wsa_proof failed: " + result.error.message;
            }
            else
            {
                wsa::nativedata::AdoError error;
                if (!wsa::nativedata::ReadProofRowCanonical(result.connection, line, error))
                {
                    failure = L"RED: proof row read failed: " + error.message;
                }
                result.connection.Close();
            }
        }
        if (SUCCEEDED(init))
        {
            CoUninitialize();
        }
        Assert::IsTrue(failure.empty(), failure.c_str());
        return line;
    }

    BEGIN_TEST_METHOD_ATTRIBUTE(NativeProofExport)
        TEST_METHOD_ATTRIBUTE(L"TestCategory", L"Integration")
        TEST_METHOD_ATTRIBUTE(L"Scenario", L"US2-AC1")
    END_TEST_METHOD_ATTRIBUTE()
    TEST_METHOD(NativeProofExport)
    {
        if (SkipWithoutPassword(L"WSA_APP_PASSWORD"))
        {
            return;
        }

        const std::wstring line = ReadLine(App());

        Assert::AreEqual(size_t{0}, line.find(L"WSA-PROOF|"), L"RED: canonical prefix");
        const std::wstring exchange = Variable(L"WSA_PROOF_EXCHANGE_FILE");
        if (!exchange.empty())
        {
            FILE* file = nullptr;
            Assert::AreEqual(0, static_cast<int>(_wfopen_s(&file, exchange.c_str(), L"w, ccs=UTF-8")), L"exchange file must open");
            // The managed reader skips the byte order mark the CRT writes.
            fwprintf(file, L"%s\n", line.c_str());
            fclose(file);
        }
    }

    BEGIN_TEST_METHOD_ATTRIBUTE(ReadProofRowCanonical_Amount1250_IsExactlyTwoDecimals)
        TEST_METHOD_ATTRIBUTE(L"TestCategory", L"Integration")
        TEST_METHOD_ATTRIBUTE(L"Scenario", L"US2-AC3")
    END_TEST_METHOD_ATTRIBUTE()
    TEST_METHOD(ReadProofRowCanonical_Amount1250_IsExactlyTwoDecimals)
    {
        if (SkipWithoutPassword(L"WSA_APP_PASSWORD"))
        {
            return;
        }

        const std::wstring line = ReadLine(App());

        Assert::AreEqual(L"WSA-PROOF|1|ALDER|12.50|2026-01-01", line.c_str(), L"RED: amount must keep two decimals");
    }

    BEGIN_TEST_METHOD_ATTRIBUTE(ReadProofRowCanonical_TimeZoneUtcMinus12AndPlus14_DateUnchanged)
        TEST_METHOD_ATTRIBUTE(L"TestCategory", L"Integration")
        TEST_METHOD_ATTRIBUTE(L"Scenario", L"US2-AC5")
    END_TEST_METHOD_ATTRIBUTE()
    TEST_METHOD(ReadProofRowCanonical_TimeZoneUtcMinus12AndPlus14_DateUnchanged)
    {
        if (SkipWithoutPassword(L"WSA_APP_PASSWORD"))
        {
            return;
        }

        for (const wchar_t* zone : {L"Etc/GMT+12", L"Etc/GMT-14"})
        {
            ConnectionSettings settings = App();
            settings.sessionTimeZone = zone;

            const std::wstring line = ReadLine(settings);

            Assert::AreEqual(L"WSA-PROOF|1|ALDER|12.50|2026-01-01", line.c_str(), L"RED: date must not shift");
        }
    }
};

}
}
}
