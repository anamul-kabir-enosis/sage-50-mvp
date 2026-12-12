#include "pch.h"

#include "InteropTypes.h"

using namespace Microsoft::VisualStudio::CppUnitTestFramework;

namespace Workshop
{
namespace Native
{
namespace Interop
{

namespace
{

typedef long(__cdecl* RoundTripFn)(long, const wchar_t*, WsResult*);

// The bridge is bound at run time next to the test DLL, so no bridge header or /clr translation unit is needed here.
RoundTripFn LoadRoundTrip()
{
    HMODULE self = nullptr;
    ::GetModuleHandleExW(GET_MODULE_HANDLE_EX_FLAG_FROM_ADDRESS | GET_MODULE_HANDLE_EX_FLAG_UNCHANGED_REFCOUNT,
        reinterpret_cast<LPCWSTR>(&LoadRoundTrip), &self);
    wchar_t path[MAX_PATH] = {};
    ::GetModuleFileNameW(self, path, MAX_PATH);
    wchar_t* slash = wcsrchr(path, L'\\');
    Assert::IsNotNull(slash, L"the test module path has no folder");
    wcscpy_s(slash + 1, MAX_PATH - (slash + 1 - path), L"Workshop.Bridge.dll");
    HMODULE bridge = ::LoadLibraryW(path);
    Assert::IsNotNull(bridge, (std::wstring(L"Workshop.Bridge.dll did not load from ") + path).c_str());
    RoundTripFn fn = reinterpret_cast<RoundTripFn>(::GetProcAddress(bridge, "WsBridge_RoundTripResult"));
    Assert::IsNotNull(fn, L"WsBridge_RoundTripResult is not exported");
    return fn;
}

void ExpectRoundTrip(RoundTripFn fn, long code, const std::wstring& message, const std::wstring& expected, const wchar_t* label)
{
    WsResult out = {};
    long hr = fn(code, message.c_str(), &out);
    std::wstring because = std::wstring(L"RED: ") + label;
    Assert::AreEqual(0L, hr, because.c_str());
    Assert::AreEqual(code, out.code, because.c_str());
    Assert::AreEqual(expected, std::wstring(out.message), because.c_str());
}

}

TEST_CLASS(BridgeMarshalingTests)
{
public:
    BEGIN_TEST_METHOD_ATTRIBUTE(WsResultToString_NonAsciiCrLfQuotes1024And1025Chars_RoundTrips)
        TEST_METHOD_ATTRIBUTE(L"TestCategory", L"Unit")
        TEST_METHOD_ATTRIBUTE(L"Scenario", L"US3-AC5")
    END_TEST_METHOD_ATTRIBUTE()
    TEST_METHOD(WsResultToString_NonAsciiCrLfQuotes1024And1025Chars_RoundTrips)
    {
        RoundTripFn fn = LoadRoundTrip();

        std::wstring nonAscii = L"Zahlung \u2014 f\u00E4llig \u65E5\u672C\u8A9E";
        ExpectRoundTrip(fn, 2002, nonAscii, nonAscii, L"non-ASCII message changed");

        std::wstring lines = L"first\r\nsecond \"quoted\" 'single'";
        ExpectRoundTrip(fn, 1001, lines, lines, L"CR/LF or quotes changed");

        ExpectRoundTrip(fn, 3003, L"", L"", L"empty message changed");

        std::wstring exact(1024, L'a');
        ExpectRoundTrip(fn, 3003, exact, exact, L"1024-character message changed");

        std::wstring over(1025, L'b');
        ExpectRoundTrip(fn, 3003, over, std::wstring(1024, L'b'), L"1025-character message was not truncated to 1024");

        WsResult nullMessage = {};
        long hr = fn(1001, nullptr, &nullMessage);
        Assert::AreEqual(0L, hr, L"RED: null message call failed");
        Assert::AreEqual(1001L, nullMessage.code, L"RED: null message changed the code");
        Assert::AreEqual(std::wstring(), std::wstring(nullMessage.message), L"RED: a null message is not the empty string");
    }
};

}
}
}
