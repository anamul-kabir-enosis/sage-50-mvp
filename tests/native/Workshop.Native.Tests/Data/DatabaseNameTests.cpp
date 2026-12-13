#include "pch.h"

#include "../../../../src/native/Workshop.NativeData/AdoConnectionFactory.h"

using namespace Microsoft::VisualStudio::CppUnitTestFramework;
using wsa::nativedata::DatabaseName;

namespace Workshop
{
namespace Native
{
namespace Data
{

TEST_CLASS(DatabaseNameTests)
{
public:
    BEGIN_TEST_METHOD_ATTRIBUTE(Create_WsaCatalog_ReturnsValue)
        TEST_METHOD_ATTRIBUTE(L"TestCategory", L"Unit")
        TEST_METHOD_ATTRIBUTE(L"Scenario", L"US4-AC1")
    END_TEST_METHOD_ATTRIBUTE()
    TEST_METHOD(Create_WsaCatalog_ReturnsValue)
    {
        DatabaseName name;
        std::wstring error;
        Assert::IsTrue(DatabaseName::TryCreate(L"wsa_catalog", name, error), L"RED: wsa_catalog must be accepted");
        Assert::AreEqual(std::wstring(L"wsa_catalog"), name.Value());
        Assert::AreEqual(std::wstring(L"\"wsa_catalog\""), name.QuotedIdentifier());
    }

    BEGIN_TEST_METHOD_ATTRIBUTE(Create_NameWithSemicolonAndSpaces_IsRejectedNamingCharacter)
        TEST_METHOD_ATTRIBUTE(L"TestCategory", L"Unit")
        TEST_METHOD_ATTRIBUTE(L"Scenario", L"US4-AC2")
    END_TEST_METHOD_ATTRIBUTE()
    TEST_METHOD(Create_NameWithSemicolonAndSpaces_IsRejectedNamingCharacter)
    {
        DatabaseName name;
        std::wstring error;
        Assert::IsFalse(DatabaseName::TryCreate(L"wsa;x y", name, error), L"RED: name with ; and spaces must be rejected");
        Assert::IsTrue(error.find(L";") != std::wstring::npos, L"RED: the message must name the rejected character");
        Assert::IsTrue(error.find(L"a-z") != std::wstring::npos, L"RED: the message must state the allowed form");
    }

    BEGIN_TEST_METHOD_ATTRIBUTE(Create_EmptyName_IsRejectedStatingFormAndLength)
        TEST_METHOD_ATTRIBUTE(L"TestCategory", L"Unit")
        TEST_METHOD_ATTRIBUTE(L"Scenario", L"US4-AC3")
    END_TEST_METHOD_ATTRIBUTE()
    TEST_METHOD(Create_EmptyName_IsRejectedStatingFormAndLength)
    {
        DatabaseName name;
        std::wstring error;
        Assert::IsFalse(DatabaseName::TryCreate(L"", name, error), L"RED: empty name must be rejected");
        Assert::IsTrue(error.find(L"a-z") != std::wstring::npos && error.find(L"63") != std::wstring::npos,
                       L"RED: the message must state form and length");
    }

    BEGIN_TEST_METHOD_ATTRIBUTE(Create_64Characters_IsRejectedAnd63Accepted)
        TEST_METHOD_ATTRIBUTE(L"TestCategory", L"Unit")
        TEST_METHOD_ATTRIBUTE(L"Scenario", L"US4-AC5")
    END_TEST_METHOD_ATTRIBUTE()
    TEST_METHOD(Create_64Characters_IsRejectedAnd63Accepted)
    {
        DatabaseName name;
        std::wstring error;
        Assert::IsTrue(DatabaseName::TryCreate(std::wstring(63, L'a'), name, error), L"RED: 63 characters must be accepted");
        Assert::IsFalse(DatabaseName::TryCreate(std::wstring(64, L'a'), name, error), L"RED: 64 characters must be rejected");
        Assert::IsTrue(error.find(L"63") != std::wstring::npos, L"RED: the message must state the limit");
    }
};

}
}
}
