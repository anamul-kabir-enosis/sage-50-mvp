#include "pch.h"

#include "resource.h"

using namespace Microsoft::VisualStudio::CppUnitTestFramework;

namespace Workshop
{
namespace Native
{
namespace Interop
{

namespace
{

struct NamedId
{
    const wchar_t* name;
    unsigned value;
};

const NamedId kDiagCommandIds[] = {
    { L"ID_DIAG_HELLO", ID_DIAG_HELLO },
    { L"ID_DIAG_INJECT_ERROR", ID_DIAG_INJECT_ERROR },
    { L"ID_DIAG_INJECT_NATIVE_EXCEPTION", ID_DIAG_INJECT_NATIVE_EXCEPTION },
    { L"ID_DIAG_SELFTEST", ID_DIAG_SELFTEST },
};

const NamedId kDiagStringIds[] = {
    { L"IDS_DIAG_MENU_CAPTION", IDS_DIAG_MENU_CAPTION },
    { L"IDS_DIAG_HELLO", IDS_DIAG_HELLO },
    { L"IDS_DIAG_INJECT_ERROR", IDS_DIAG_INJECT_ERROR },
    { L"IDS_DIAG_INJECT_NATIVE_EXCEPTION", IDS_DIAG_INJECT_NATIVE_EXCEPTION },
    { L"IDS_DIAG_SELFTEST", IDS_DIAG_SELFTEST },
};

// The other shell identifiers (ids_shell.h) the diagnostics identifiers must not collide with; the other ids_*.h headers define none.
const NamedId kOtherShellIds[] = {
    { L"IDR_MAINFRAME", IDR_MAINFRAME },
    { L"ID_COMPANY_CREATE", ID_COMPANY_CREATE },
    { L"ID_COMPANY_OPEN", ID_COMPANY_OPEN },
    { L"ID_COMPANY_CLOSE", ID_COMPANY_CLOSE },
    { L"ID_COMPANY_SWITCH", ID_COMPANY_SWITCH },
    { L"ID_COMPANY_SESSION_STATUS", ID_COMPANY_SESSION_STATUS },
    { L"ID_COMPANY_EXIT", ID_COMPANY_EXIT },
    { L"ID_MAINTAIN_CUSTOMERS", ID_MAINTAIN_CUSTOMERS },
    { L"ID_MAINTAIN_VENDORS", ID_MAINTAIN_VENDORS },
    { L"ID_MAINTAIN_STOCK_ITEMS", ID_MAINTAIN_STOCK_ITEMS },
    { L"ID_TASKS_NEW_SALES_INVOICE", ID_TASKS_NEW_SALES_INVOICE },
    { L"ID_LISTS_SALES_INVOICES", ID_LISTS_SALES_INVOICES },
    { L"IDS_NOT_AVAILABLE_YET", IDS_NOT_AVAILABLE_YET },
};

}

TEST_CLASS(DiagnosticsIdsCollisionTests)
{
public:
    BEGIN_TEST_METHOD_ATTRIBUTE(DiagnosticsIds_AllHeadersIncluded_StayInShellRangeAndCollideWithNothing)
        TEST_METHOD_ATTRIBUTE(L"TestCategory", L"Unit")
        TEST_METHOD_ATTRIBUTE(L"Scenario", L"US2-guard")
    END_TEST_METHOD_ATTRIBUTE()
    TEST_METHOD(DiagnosticsIds_AllHeadersIncluded_StayInShellRangeAndCollideWithNothing)
    {
        std::set<unsigned> seen;
        for (const NamedId& id : kOtherShellIds)
        {
            Assert::IsTrue(seen.insert(id.value).second, id.name);
        }

        for (const NamedId& id : kDiagCommandIds)
        {
            std::wstring because = std::wstring(id.name) + L" must lie in 100-1999 and share no value";
            Assert::IsTrue(id.value >= 100 && id.value <= 1999, because.c_str());
            Assert::IsTrue(seen.insert(id.value).second, because.c_str());
        }

        for (const NamedId& id : kDiagStringIds)
        {
            std::wstring because = std::wstring(id.name) + L" must lie in 210-219 and share no value";
            Assert::IsTrue(id.value >= 210 && id.value <= 219, because.c_str());
            Assert::IsTrue(seen.insert(id.value).second, because.c_str());
        }
    }
};

}
}
}
