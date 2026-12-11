#include "pch.h"

#include "ids_shell.h"
#include "ids_company.h"
#include "ids_session.h"
#include "ids_item.h"
#include "ids_invoice.h"

#include "CommandHandlers.h"

using namespace Microsoft::VisualStudio::CppUnitTestFramework;

namespace Workshop
{
namespace Native
{
namespace Ids
{

namespace
{

struct Range
{
    const wchar_t* header;
    unsigned first;
    unsigned last;
};

const Range kShellRange = { L"ids_shell.h", 100, 1999 };
const Range kCompanyRange = { L"ids_company.h", 2000, 2999 };
const Range kSessionRange = { L"ids_session.h", 3000, 3499 };
const Range kItemRange = { L"ids_item.h", 5000, 5999 };
const Range kInvoiceRange = { L"ids_invoice.h", 6000, 6999 };

bool InRange(const Range& range, unsigned value)
{
    return value >= range.first && value <= range.last;
}

struct NamedId
{
    const wchar_t* name;
    unsigned value;
};

// Every symbol of the five headers. Only ids_shell.h defines symbols in this ticket.
const NamedId kShellIds[] = {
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

TEST_CLASS(ResourceIdTests)
{
public:
    BEGIN_TEST_METHOD_ATTRIBUTE(Ids_AllHeadersIncludedTogether_StayInReservedRangesWithInclusiveBoundaries)
        TEST_METHOD_ATTRIBUTE(L"TestCategory", L"Unit")
        TEST_METHOD_ATTRIBUTE(L"Scenario", L"US5-AC4")
    END_TEST_METHOD_ATTRIBUTE()
    TEST_METHOD(Ids_AllHeadersIncludedTogether_StayInReservedRangesWithInclusiveBoundaries)
    {
        Assert::IsTrue(InRange(kShellRange, 100) && InRange(kShellRange, 1999), L"shell boundaries are inclusive");
        Assert::IsFalse(InRange(kShellRange, 99) || InRange(kShellRange, 2000), L"shell range ends at its boundaries");
        Assert::IsTrue(InRange(kCompanyRange, 2000) && InRange(kCompanyRange, 2999));
        Assert::IsTrue(InRange(kSessionRange, 3000) && InRange(kSessionRange, 3499));
        Assert::IsTrue(InRange(kItemRange, 5000) && InRange(kItemRange, 5999));
        Assert::IsTrue(InRange(kInvoiceRange, 6000) && InRange(kInvoiceRange, 6999));

        for (const NamedId& id : kShellIds)
        {
            std::wstring because = std::wstring(id.name) + L" must lie in the shell range " + kShellRange.header;
            Assert::IsTrue(InRange(kShellRange, id.value), because.c_str());
        }

        std::size_t count = 0;
        const wsa::shell::cmd::StubCommand* table = wsa::shell::cmd::StubCommandTable(&count);
        Assert::AreEqual(static_cast<size_t>(10), count, L"RED: the shell must register its ten stub commands");
        for (std::size_t i = 0; i < count; ++i)
        {
            Assert::IsTrue(InRange(kShellRange, table[i].id), L"every registered command id lies in the shell range");
        }
    }

    BEGIN_TEST_METHOD_ATTRIBUTE(Ids_AllHeadersIncludedTogether_ShareNoValue)
        TEST_METHOD_ATTRIBUTE(L"TestCategory", L"Unit")
        TEST_METHOD_ATTRIBUTE(L"Scenario", L"US5-AC4")
    END_TEST_METHOD_ATTRIBUTE()
    TEST_METHOD(Ids_AllHeadersIncludedTogether_ShareNoValue)
    {
        std::set<unsigned> headerValues;
        for (const NamedId& id : kShellIds)
        {
            std::wstring because = std::wstring(id.name) + L" shares its value with another identifier";
            Assert::IsTrue(headerValues.insert(id.value).second, because.c_str());
        }

        std::size_t count = 0;
        const wsa::shell::cmd::StubCommand* table = wsa::shell::cmd::StubCommandTable(&count);
        Assert::AreEqual(static_cast<size_t>(10), count, L"RED: the shell must register its ten stub commands");

        std::set<unsigned> registered;
        for (std::size_t i = 0; i < count; ++i)
        {
            Assert::IsTrue(headerValues.count(table[i].id) == 1, L"a registered command id must be defined in the headers");
            Assert::IsTrue(registered.insert(table[i].id).second, L"no two registered commands share an id");
        }
    }
};

}
}
}
