#include "pch.h"

#include "SessionCoordinator.h"

using namespace Microsoft::VisualStudio::CppUnitTestFramework;

namespace Workshop
{
namespace Native
{
namespace Shell
{

TEST_CLASS(SessionCoordinatorTests)
{
public:
    BEGIN_TEST_METHOD_ATTRIBUTE(IsReady_StubSession_ReturnsFalse)
        TEST_METHOD_ATTRIBUTE(L"TestCategory", L"Unit")
        TEST_METHOD_ATTRIBUTE(L"Scenario", L"US5-AC2")
    END_TEST_METHOD_ATTRIBUTE()
    TEST_METHOD(IsReady_StubSession_ReturnsFalse)
    {
        wsa::shell::SessionCoordinator coordinator;

        Assert::IsFalse(coordinator.IsReady(), L"RED: the stub session must never report Ready in this ticket");
    }
};

}
}
}
