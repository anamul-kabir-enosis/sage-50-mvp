#include "pch.h"

#include "TestDb.h"

using namespace Microsoft::VisualStudio::CppUnitTestFramework;
using wsa::nativedata::DatabaseName;
using wsa::testing::TestDbStatements;

namespace Workshop
{
namespace Native
{
namespace Data
{

TEST_CLASS(QuotedIdentifierTests)
{
public:
    BEGIN_TEST_METHOD_ATTRIBUTE(Quote_WsaCAlder_IsDoubleQuotedInTestDbStatements)
        TEST_METHOD_ATTRIBUTE(L"TestCategory", L"Unit")
        TEST_METHOD_ATTRIBUTE(L"Scenario", L"US4-AC4")
    END_TEST_METHOD_ATTRIBUTE()
    TEST_METHOD(Quote_WsaCAlder_IsDoubleQuotedInTestDbStatements)
    {
        DatabaseName name;
        std::wstring error;
        Assert::IsTrue(DatabaseName::TryCreate(L"wsa_c_alder", name, error), L"wsa_c_alder must be accepted");
        Assert::AreEqual(std::wstring(L"\"wsa_c_alder\""), name.QuotedIdentifier());
        Assert::AreEqual(std::wstring(L"CREATE DATABASE \"wsa_c_alder\""), TestDbStatements::CreateDatabase(name),
                         L"RED: the create statement must be built from the quoted name only");
        Assert::AreEqual(std::wstring(L"DROP DATABASE \"wsa_c_alder\""), TestDbStatements::DropDatabase(name),
                         L"RED: the drop statement must be built from the quoted name only");
    }
};

}
}
}
