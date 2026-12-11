#include "pch.h"

#include <stdexcept>

#include "InteropTypes.h"
#include "ResultTranslation.h"
#include "ErrorGuard.h"

using namespace Microsoft::VisualStudio::CppUnitTestFramework;

namespace Workshop
{
namespace Native
{
namespace Interop
{

TEST_CLASS(ErrorGuardTests)
{
public:
    BEGIN_TEST_METHOD_ATTRIBUTE(GuardCall_CppAndSehEscape_Returns9000WithGenericMessage)
        TEST_METHOD_ATTRIBUTE(L"TestCategory", L"Unit")
        TEST_METHOD_ATTRIBUTE(L"Scenario", L"US3-AC6")
    END_TEST_METHOD_ATTRIBUTE()
    TEST_METHOD(GuardCall_CppAndSehEscape_Returns9000WithGenericMessage)
    {
        WsResult cpp = {};
        std::wstring cppDetail;
        wsa::interop::GuardCall([] { throw std::runtime_error("native boom"); }, &cpp, &cppDetail);
        Assert::AreEqual(9000L, cpp.code, L"RED: a C++ exception did not become code 9000");
        Assert::AreEqual(std::wstring(L"An unexpected error occurred."), std::wstring(cpp.message), L"RED: C++ escape message is not the generic one");
        Assert::IsTrue(cppDetail.find(L"native boom") != std::wstring::npos, L"RED: the C++ cause was not captured for the log");

        WsResult seh = {};
        std::wstring sehDetail;
        wsa::interop::GuardCall([] { ::RaiseException(EXCEPTION_ACCESS_VIOLATION, EXCEPTION_NONCONTINUABLE, 0, nullptr); }, &seh, &sehDetail);
        Assert::AreEqual(9000L, seh.code, L"RED: a structured exception did not become code 9000");
        Assert::AreEqual(std::wstring(L"An unexpected error occurred."), std::wstring(seh.message), L"RED: SEH escape message is not the generic one");
        Assert::IsFalse(sehDetail.empty(), L"RED: the structured-exception cause was not captured for the log");

        WsResult quiet = {};
        std::wstring quietDetail;
        bool ran = false;
        wsa::interop::GuardCall([&ran] { ran = true; }, &quiet, &quietDetail);
        Assert::IsTrue(ran, L"RED: the guarded body did not run");
        Assert::AreEqual(0L, quiet.code, L"RED: a call that does not throw did not return 0");
        Assert::AreEqual(std::wstring(), std::wstring(quiet.message), L"RED: a call that does not throw has a message");
    }
};

}
}
}
