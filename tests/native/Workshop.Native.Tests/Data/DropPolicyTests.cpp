#include "pch.h"

#include "TestDb.h"

using namespace Microsoft::VisualStudio::CppUnitTestFramework;
using wsa::nativedata::ConnectionSettings;
using wsa::nativedata::DatabaseName;
using wsa::testing::DropPolicy;
using wsa::testing::TestDb;

namespace Workshop
{
namespace Native
{
namespace Data
{

TEST_CLASS(DropPolicyTests)
{
public:
    BEGIN_TEST_METHOD_ATTRIBUTE(IsDroppable_PostgresAndCatalogNames_IsFalse)
        TEST_METHOD_ATTRIBUTE(L"TestCategory", L"Unit")
        TEST_METHOD_ATTRIBUTE(L"Scenario", L"US5-AC2")
    END_TEST_METHOD_ATTRIBUTE()
    TEST_METHOD(IsDroppable_PostgresAndCatalogNames_IsFalse)
    {
        for (const wchar_t* protectedName : {L"postgres", L"wsa_catalog_wsa05"})
        {
            // The guard: a drop is requested only after the pure policy has refused the name.
            Assert::IsFalse(DropPolicy::IsDroppable(protectedName), L"RED: protected name must be refused");

            DatabaseName name;
            std::wstring error;
            Assert::IsTrue(DatabaseName::TryCreate(protectedName, name, error));
            ConnectionSettings unreachable;
            unreachable.port = 1; // nothing listens there, so no server can be reached from this test

            Assert::IsFalse(TestDb::Drop(unreachable, name, error), L"RED: drop must be refused");
            Assert::AreEqual(DropPolicy::RefusalMessage(protectedName), error, L"RED: refusal must precede any connection");
            Assert::IsTrue(error.find(L"wsa_test_") != std::wstring::npos && error.find(L"wsa_c_") != std::wstring::npos,
                           L"RED: refusal must name the allowed prefixes");
        }
    }

    BEGIN_TEST_METHOD_ATTRIBUTE(IsDroppable_EachNameInSharedCasesFile_MatchesExpectedAnswer)
        TEST_METHOD_ATTRIBUTE(L"TestCategory", L"Unit")
        TEST_METHOD_ATTRIBUTE(L"Scenario", L"US5-AC4")
    END_TEST_METHOD_ATTRIBUTE()
    TEST_METHOD(IsDroppable_EachNameInSharedCasesFile_MatchesExpectedAnswer)
    {
        const auto cases = wsa::testing::LoadDropPolicyCases();
        Assert::IsFalse(cases.empty(), L"DropPolicyCases.txt has no cases");

        std::wstring wrong;
        for (const auto& entry : cases)
        {
            if (DropPolicy::IsDroppable(entry.first) != entry.second)
            {
                wrong += L"'" + entry.first + L"' ";
            }
        }

        Assert::IsTrue(wrong.empty(), (L"RED: the policy answer differs from the shared list: " + wrong).c_str());
    }

    BEGIN_TEST_METHOD_ATTRIBUTE(IsDroppable_ConfiguredCatalogWithAllowedPrefix_IsFalse)
        TEST_METHOD_ATTRIBUTE(L"TestCategory", L"Unit")
        TEST_METHOD_ATTRIBUTE(L"Scenario", L"US5-AC2")
    END_TEST_METHOD_ATTRIBUTE()
    TEST_METHOD(IsDroppable_ConfiguredCatalogWithAllowedPrefix_IsFalse)
    {
        const wchar_t* catalog = L"wsa_test_configured_catalog";
        wchar_t previous[128] = {};
        const DWORD length = GetEnvironmentVariableW(L"WSA_CATALOG_DB", previous, 128);
        SetEnvironmentVariableW(L"WSA_CATALOG_DB", catalog);

        const bool droppable = DropPolicy::IsDroppable(catalog);

        SetEnvironmentVariableW(L"WSA_CATALOG_DB", length > 0 && length < 128 ? previous : nullptr);
        Assert::IsFalse(droppable, L"RED: the configured catalog must be refused");
    }
};

}
}
}
