#include "pch.h"

#include "InteropTypes.h"
#include "ResultTranslation.h"

using namespace Microsoft::VisualStudio::CppUnitTestFramework;

namespace Workshop
{
namespace Native
{
namespace Interop
{

namespace
{

struct Case
{
    long code;
    const wchar_t* message;
};

void ExpectKept(const Case& c, const wchar_t* label)
{
    WsResult result = {};
    wsa::interop::MakeResult(&result, c.code, c.message);

    std::wstring because = std::wstring(L"RED: code ") + std::to_wstring(c.code) + L" " + label;
    Assert::AreEqual(static_cast<unsigned>(sizeof(WsResult)), result.structSize, because.c_str());
    Assert::AreEqual(c.code, result.code, because.c_str());
    Assert::AreEqual(std::wstring(c.message), std::wstring(result.message), because.c_str());
    Assert::AreEqual(c.code == 0, wsa::interop::IsSuccess(result), because.c_str());
}

}

TEST_CLASS(InteropResultTests)
{
public:
    BEGIN_TEST_METHOD_ATTRIBUTE(RoundTrip_Codes0_1001_2002_KeepCodeAndMessage)
        TEST_METHOD_ATTRIBUTE(L"TestCategory", L"Unit")
        TEST_METHOD_ATTRIBUTE(L"Scenario", L"US3-AC3")
    END_TEST_METHOD_ATTRIBUTE()
    TEST_METHOD(RoundTrip_Codes0_1001_2002_KeepCodeAndMessage)
    {
        const Case cases[] = {
            { 0, L"Completed" },
            { 1001, L"Injected native failure" },
            { 2002, L"Raise error requested" },
        };
        for (const Case& c : cases)
        {
            ExpectKept(c, L"changed by MakeResult");
        }
    }

    BEGIN_TEST_METHOD_ATTRIBUTE(RoundTrip_OutOfSetCodesAndUnusualMessages_AreUnchanged)
        TEST_METHOD_ATTRIBUTE(L"TestCategory", L"Unit")
        TEST_METHOD_ATTRIBUTE(L"Scenario", L"US3-AC5")
    END_TEST_METHOD_ATTRIBUTE()
    TEST_METHOD(RoundTrip_OutOfSetCodesAndUnusualMessages_AreUnchanged)
    {
        const Case cases[] = {
            { 3003, L"Unknown but valid" },
            { 1001, L"" },
            { 2002, L"Zahlung \u2014 f\u00E4llig" },
            { 2002, L"line one\r\nline \"two\"" },
        };
        for (const Case& c : cases)
        {
            ExpectKept(c, L"or its message changed");
        }

        WsResult nullMessage = {};
        wsa::interop::MakeResult(&nullMessage, 1001, nullptr);
        Assert::AreEqual(1001L, nullMessage.code, L"RED: null message changed the code");
        Assert::AreEqual(std::wstring(), std::wstring(nullMessage.message), L"RED: a null message is not the empty string");

        std::wstring over(1025, L'x');
        WsResult truncated = {};
        wsa::interop::MakeResult(&truncated, 3003, over.c_str());
        Assert::AreEqual(static_cast<std::size_t>(1024), std::wstring(truncated.message).size(), L"RED: a 1025-character message is not cut to 1024");
    }
};

}
}
}
