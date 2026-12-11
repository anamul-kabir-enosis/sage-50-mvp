#include "pch.h"

#include "CommandHandlers.h"
#include "SessionCoordinator.h"

using namespace Microsoft::VisualStudio::CppUnitTestFramework;

namespace Workshop
{
namespace Native
{
namespace Shell
{

namespace
{

class RecordingNotifier : public wsa::shell::IUserNotifier
{
public:
    void Show(const wchar_t* text) override
    {
        messages.push_back(text == nullptr ? std::wstring() : std::wstring(text));
    }

    std::vector<std::wstring> messages;
};

struct NamedHandler
{
    const wchar_t* name;
    void (*handler)(wsa::shell::IUserNotifier&);
};

const NamedHandler kStubHandlers[] = {
    { L"CompanyCreate", &wsa::shell::cmd::CompanyCreate },
    { L"CompanyOpen", &wsa::shell::cmd::CompanyOpen },
    { L"CompanyClose", &wsa::shell::cmd::CompanyClose },
    { L"CompanySwitch", &wsa::shell::cmd::CompanySwitch },
    { L"CompanySessionStatus", &wsa::shell::cmd::CompanySessionStatus },
    { L"MaintainCustomers", &wsa::shell::cmd::MaintainCustomers },
    { L"MaintainVendors", &wsa::shell::cmd::MaintainVendors },
    { L"MaintainStockItems", &wsa::shell::cmd::MaintainStockItems },
    { L"TasksNewSalesInvoice", &wsa::shell::cmd::TasksNewSalesInvoice },
    { L"ListsSalesInvoices", &wsa::shell::cmd::ListsSalesInvoices },
};

}

TEST_CLASS(StubCommandTests)
{
public:
    BEGIN_TEST_METHOD_ATTRIBUTE(NotAvailableYet_EveryStubHandlerInvokedDirectly_ShowsMessageOnce)
        TEST_METHOD_ATTRIBUTE(L"TestCategory", L"Unit")
        TEST_METHOD_ATTRIBUTE(L"Scenario", L"US5-AC3")
    END_TEST_METHOD_ATTRIBUTE()
    TEST_METHOD(NotAvailableYet_EveryStubHandlerInvokedDirectly_ShowsMessageOnce)
    {
        for (const NamedHandler& entry : kStubHandlers)
        {
            RecordingNotifier notifier;

            entry.handler(notifier);

            std::wstring because = std::wstring(L"RED: ") + entry.name + L" must show exactly one message";
            Assert::AreEqual(static_cast<size_t>(1), notifier.messages.size(), because.c_str());
            Assert::AreEqual(std::wstring(L"Not available yet"), notifier.messages[0], because.c_str());
        }
    }

    BEGIN_TEST_METHOD_ATTRIBUTE(StubHandler_Invoked_LeavesSessionStateUnchanged)
        TEST_METHOD_ATTRIBUTE(L"TestCategory", L"Unit")
        TEST_METHOD_ATTRIBUTE(L"Scenario", L"US5-AC3")
    END_TEST_METHOD_ATTRIBUTE()
    TEST_METHOD(StubHandler_Invoked_LeavesSessionStateUnchanged)
    {
        wsa::shell::SessionCoordinator coordinator;
        Assert::IsFalse(coordinator.IsReady(), L"RED: the session must start not Ready");

        for (const NamedHandler& entry : kStubHandlers)
        {
            RecordingNotifier notifier;

            entry.handler(notifier);

            std::wstring because = std::wstring(L"RED: ") + entry.name + L" must not change the session state";
            Assert::IsFalse(coordinator.IsReady(), because.c_str());
            Assert::AreEqual(static_cast<size_t>(1), notifier.messages.size(), because.c_str());
        }
    }
};

}
}
}
