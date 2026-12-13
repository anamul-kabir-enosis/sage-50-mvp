#include "pch.h"

#include <stdexcept>

#include "../../../../src/bridge/Workshop.Bridge/NativeCallbacks.h"

using namespace Microsoft::VisualStudio::CppUnitTestFramework;

namespace Workshop
{
namespace Native
{
namespace Interop
{

namespace
{

// The /clr translation unit under test is the bridge's NativeCallbacks.cpp: a /clr file here would stop vstest running this DLL.
decltype(&WsBridge_RunTaskGuarded) LoadRunTaskGuarded()
{
    HMODULE self = nullptr;
    ::GetModuleHandleExW(GET_MODULE_HANDLE_EX_FLAG_FROM_ADDRESS | GET_MODULE_HANDLE_EX_FLAG_UNCHANGED_REFCOUNT,
        reinterpret_cast<LPCWSTR>(&LoadRunTaskGuarded), &self);
    wchar_t path[MAX_PATH] = {};
    ::GetModuleFileNameW(self, path, MAX_PATH);
    wchar_t* slash = wcsrchr(path, L'\\');
    Assert::IsNotNull(slash, L"the test module path has no folder");
    wcscpy_s(slash + 1, MAX_PATH - (slash + 1 - path), L"Workshop.Bridge.dll");
    HMODULE bridge = ::LoadLibraryW(path);
    Assert::IsNotNull(bridge, (std::wstring(L"Workshop.Bridge.dll did not load from ") + path).c_str());
    auto fn = reinterpret_cast<decltype(&WsBridge_RunTaskGuarded)>(::GetProcAddress(bridge, "WsBridge_RunTaskGuarded"));
    Assert::IsNotNull(fn, L"WsBridge_RunTaskGuarded is not exported");
    return fn;
}

void ThrowCpp(void*, const WsTaskRequest*, WsResult*)
{
    throw std::runtime_error("native boom");
}

void RaiseSeh(void*, const WsTaskRequest*, WsResult*)
{
    ::RaiseException(EXCEPTION_ACCESS_VIOLATION, EXCEPTION_NONCONTINUABLE, 0, nullptr);
}

void ExpectGenericFailure(void (*runTask)(void*, const WsTaskRequest*, WsResult*), const wchar_t* leg)
{
    WsNativeCallbacks callbacks = {};
    callbacks.structSize = sizeof(callbacks);
    callbacks.RunTask = runTask;
    WsTaskRequest request = {};
    request.structSize = sizeof(request);
    WsResult out = {};
    Assert::AreEqual(0L, LoadRunTaskGuarded()(&callbacks, &request, &out), leg);
    Assert::AreEqual(9000L, out.code, leg);
    Assert::AreEqual(std::wstring(L"An unexpected error occurred."), std::wstring(out.message), leg);
}

}

TEST_CLASS(ErrorGuardManagedIncludeTests)
{
public:
    BEGIN_TEST_METHOD_ATTRIBUTE(GuardCall_FromClrTranslationUnit_CppAndSehLegsReturn9000)
        TEST_METHOD_ATTRIBUTE(L"TestCategory", L"Unit")
        TEST_METHOD_ATTRIBUTE(L"Scenario", L"US3-AC6")
    END_TEST_METHOD_ATTRIBUTE()
    TEST_METHOD(GuardCall_FromClrTranslationUnit_CppAndSehLegsReturn9000)
    {
        ExpectGenericFailure(&ThrowCpp, L"C++ exception leg");
        ExpectGenericFailure(&RaiseSeh, L"structured exception leg");
    }
};

}
}
}
