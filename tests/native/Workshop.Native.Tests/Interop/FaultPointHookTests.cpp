#include "pch.h"

#ifdef WSA_TEST_HOOKS

#include <windows.h>

#include <cstring>
#include <string>

#include "testhooks/FaultPoints.h"

using namespace Microsoft::VisualStudio::CppUnitTestFramework;

namespace
{

// Sets WSA_FAULTS for one test and puts the previous value back.
class FaultSetting
{
public:
    explicit FaultSetting(const wchar_t* value)
    {
        const DWORD size = ::GetEnvironmentVariableW(L"WSA_FAULTS", nullptr, 0);
        if (size != 0)
        {
            std::wstring previous(size, L'\0');
            previous.resize(::GetEnvironmentVariableW(L"WSA_FAULTS", &previous[0], size));
            m_previous = previous;
            m_hadPrevious = true;
        }
        Set(value);
    }

    ~FaultSetting()
    {
        ::SetEnvironmentVariableW(L"WSA_FAULTS", m_hadPrevious ? m_previous.c_str() : nullptr);
    }

    FaultSetting(const FaultSetting&) = delete;
    FaultSetting& operator=(const FaultSetting&) = delete;

    void Set(const wchar_t* value)
    {
        ::SetEnvironmentVariableW(L"WSA_FAULTS", value);
    }

private:
    std::wstring m_previous;
    bool m_hadPrevious = false;
};

const char* const kPointNames[] =
{
    "provision.after_create_db",
    "provision.before_ready",
    "posting.after_stock_write",
    "posting.before_commit",
    "item.before_commit",
    "open.after_native_connect",
    "open.after_managed_connect",
    "close.during_critical_write",
    "diag.selftest",
    "provision.migrate",
    "provision.validate",
    "provision.reserve_barrier",
    "provision.catalog_refusal",
};

}

namespace Workshop
{
namespace Native
{
namespace Interop
{

TEST_CLASS(FaultPointHookTests)
{
public:
    BEGIN_TEST_METHOD_ATTRIBUTE(Reach_BlockNeverSignalled_ReturnsInjectedCodeAfterTimeout)
        TEST_METHOD_ATTRIBUTE(L"TestCategory", L"Unit")
        TEST_METHOD_ATTRIBUTE(L"Scenario", L"US2-AC4")
    END_TEST_METHOD_ATTRIBUTE()
    TEST_METHOD(Reach_BlockNeverSignalled_ReturnsInjectedCodeAfterTimeout)
    {
        FaultSetting setting(L"diag.selftest:block:wsa07_never");

        const ULONGLONG start = ::GetTickCount64();
        const long code = wsa::testhooks::Reach("diag.selftest");
        const ULONGLONG elapsed = ::GetTickCount64() - start;

        Assert::AreEqual(9001L, code, L"RED: a block that is never signalled did not report 9001");
        Assert::IsTrue(elapsed >= 29950, L"RED: the block ended before 30 s");
        Assert::IsTrue(elapsed <= 35000, L"RED: the block ended after 35 s");
    }

    BEGIN_TEST_METHOD_ATTRIBUTE(Reach_UnknownOrMalformedSetting_ReturnsZero)
        TEST_METHOD_ATTRIBUTE(L"TestCategory", L"Unit")
        TEST_METHOD_ATTRIBUTE(L"Scenario", L"US2-AC5")
    END_TEST_METHOD_ATTRIBUTE()
    TEST_METHOD(Reach_UnknownOrMalformedSetting_ReturnsZero)
    {
        FaultSetting setting(
            L"no.such.point:fail,diag.selftest,diag.selftest:explode,diag.selftest:delay:abc,diag.selftest:block:");

        Assert::AreEqual(0L, wsa::testhooks::Reach("diag.selftest"), L"an ignored entry changed the point");
        Assert::AreEqual(0L, wsa::testhooks::Reach("no.such.point"), L"an unknown point reported a fault");
    }

    BEGIN_TEST_METHOD_ATTRIBUTE(Reach_AllNamesSetToFail_ReturnsInjectedCodeForEach)
        TEST_METHOD_ATTRIBUTE(L"TestCategory", L"Unit")
        TEST_METHOD_ATTRIBUTE(L"Scenario", L"US2-AC9")
    END_TEST_METHOD_ATTRIBUTE()
    TEST_METHOD(Reach_AllNamesSetToFail_ReturnsInjectedCodeForEach)
    {
        std::wstring all;
        for (const char* name : kPointNames)
        {
            all += std::wstring(name, name + std::strlen(name)) + L":fail,";
        }
        FaultSetting setting(all.c_str());

        for (const char* name : kPointNames)
        {
            const std::wstring message = L"RED: no 9001 at " + std::wstring(name, name + std::strlen(name));
            Assert::AreEqual(9001L, wsa::testhooks::Reach(name), message.c_str());
        }
        for (const long other : { 0L, 1001L, 2002L, 4001L, 9000L })
        {
            Assert::AreNotEqual(other, wsa::testhooks::kInjectedFaultCode, L"the injected code is already in use");
        }

        setting.Set(L" diag.selftest:fail ,diag.selftest:explode,diag.selftest:delay:abc,diag.selftest");
        Assert::AreEqual(9001L, wsa::testhooks::Reach("diag.selftest"),
            L"RED: an ignored later entry replaced a valid one");

        setting.Set(L"diag.selftest:fail,diag.selftest:delay:0");
        Assert::AreEqual(0L, wsa::testhooks::Reach("diag.selftest"), L"the last valid entry did not win");
    }

    BEGIN_TEST_METHOD_ATTRIBUTE(Reach_ManagedOnlyModeAtNewPoint_ReturnsZero)
        TEST_METHOD_ATTRIBUTE(L"TestCategory", L"Unit")
        TEST_METHOD_ATTRIBUTE(L"Scenario", L"CC56-AC1")
    END_TEST_METHOD_ATTRIBUTE()
    TEST_METHOD(Reach_ManagedOnlyModeAtNewPoint_ReturnsZero)
    {
        FaultSetting setting(
            L"provision.migrate:hold,provision.reserve_barrier:barrier:2,"
            L"provision.catalog_refusal:refuse:target=all:phase=after_create");

        Assert::AreEqual(0L, wsa::testhooks::Reach("provision.migrate"), L"a managed-only mode was not ignored");
        Assert::AreEqual(0L, wsa::testhooks::Reach("provision.reserve_barrier"), L"a managed-only mode was not ignored");
        Assert::AreEqual(0L, wsa::testhooks::Reach("provision.catalog_refusal"), L"a managed-only mode was not ignored");
    }
};

}
}
}

#endif
