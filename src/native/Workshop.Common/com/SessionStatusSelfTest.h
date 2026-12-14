#pragma once

#include <atlbase.h>
#include <atlsafe.h>
#include <cwchar>
#include <string>

#include "SessionStatusText.h"
#include "WorkshopSessionCom.h"

typedef void (*SessionStatusSelfTestLog)(int level, const wchar_t* text); // 0 info, 1 warn, 2 error

namespace SessionStatusSelfTest
{

// Writes the passing line, or the failed check with the HRESULT of the operation.
inline bool Report(SessionStatusSelfTestLog log, bool passed, const wchar_t* passedLine,
    const wchar_t* operation, HRESULT hr)
{
    if (passed)
    {
        log(0, passedLine);
        return true;
    }

    wchar_t line[128] = {};
    swprintf_s(line, L"com selftest check failed: %ls hr=0x%08lX", operation, static_cast<unsigned long>(hr));
    log(2, line);
    return false;
}

// The answers that one session source must give.
struct ExpectedSource
{
    const wchar_t* prefix; // inserted after "com selftest "
    long state;
    const wchar_t* code;
    const wchar_t* displayName;
    const wchar_t* token;
    const wchar_t* codes; // comma-separated; null: there is no list
};

// Activates the service as a native client does and writes the outcome to the sink.
inline bool CheckActivation(SessionStatusSelfTestLog log, const wchar_t* prefix,
    CComPtr<IWorkshopSessionStatus>& status)
{
    const HRESULT hr = status.CoCreateInstance(__uuidof(WorkshopSessionStatus), nullptr, CLSCTX_INPROC_SERVER);

    wchar_t line[96] = {};
    swprintf_s(line,
        SUCCEEDED(hr) ? L"com selftest %lsactivation hr=0x%08lX" : L"com selftest %lsactivation failed hr=0x%08lX",
        prefix, static_cast<unsigned long>(hr));
    log(SUCCEEDED(hr) ? 0 : 2, line);
    return SUCCEEDED(hr);
}

inline bool Same(const CComBSTR& actual, const wchar_t* expected)
{
    return std::wcscmp(actual.m_str == nullptr ? L"" : actual.m_str, expected) == 0;
}

inline std::wstring Join(CComSafeArray<BSTR>& values)
{
    std::wstring joined;
    for (ULONG i = 0; i < values.GetCount(); ++i)
    {
        const BSTR value = values.GetAt(values.GetLowerBound() + static_cast<LONG>(i));
        joined += i == 0 ? L"" : L",";
        joined += value == nullptr ? L"" : value;
    }
    return joined;
}

// Calls all four operations and compares the answers. The token value is compared but never logged.
inline bool CheckSource(SessionStatusSelfTestLog log, const ExpectedSource& expected)
{
    CComPtr<IWorkshopSessionStatus> status;
    if (!CheckActivation(log, expected.prefix, status))
    {
        return false;
    }

    const std::wstring start = std::wstring(L"com selftest ") + expected.prefix;
    const std::wstring prefix = expected.prefix;

    long state = -1;
    HRESULT hr = status->GetState(&state);
    bool passed = Report(log, hr == S_OK && state == expected.state,
        (start + L"GetState hr=0x00000000 state=" + SessionStatusText::StateName(expected.state)).c_str(),
        (prefix + L"GetState").c_str(), hr);

    CComBSTR code;
    CComBSTR displayName;
    hr = status->GetActiveCompany(&code, &displayName);
    passed = Report(log, hr == S_OK && Same(code, expected.code) && Same(displayName, expected.displayName),
        (start + L"GetActiveCompany hr=0x00000000 code=\"" + expected.code + L"\" displayName=\""
            + expected.displayName + L"\"").c_str(),
        (prefix + L"GetActiveCompany").c_str(), hr) && passed;

    CComBSTR token;
    hr = status->GetSessionId(&token);
    passed = Report(log, hr == S_OK && Same(token, expected.token),
        (start + L"GetSessionId hr=0x00000000 token=" + (*expected.token == L'\0' ? L"empty" : L"present")).c_str(),
        (prefix + L"GetSessionId").c_str(), hr) && passed;

    SAFEARRAY* raw = nullptr;
    hr = status->ListCompanies(&raw);
    CComSafeArray<BSTR> codes;
    const bool attached = raw != nullptr && SUCCEEDED(codes.Attach(raw));
    const bool listed = expected.codes == nullptr
        ? hr == E_NOTIMPL
        : hr == S_OK && attached && Join(codes) == expected.codes;
    const std::wstring listLine = start + (expected.codes == nullptr
        ? std::wstring(L"ListCompanies hr=0x80004001 not implemented")
        : std::wstring(L"ListCompanies hr=0x00000000 codes=") + expected.codes);
    return Report(log, listed, listLine.c_str(), (prefix + L"ListCompanies").c_str(), hr) && passed;
}

// Compares the answers with those of the shipped session source.
inline bool CheckShippedSource(SessionStatusSelfTestLog log)
{
    return CheckSource(log, { L"", 0, L"", L"", L"", nullptr });
}

#ifdef _DEBUG
// Compares the answers with the values of SelfTestProbeSource.
inline bool CheckProbeSource(SessionStatusSelfTestLog log)
{
    return CheckSource(log, { L"probe ", 2, L"ALDER", L"Alder Workshop", L"TOKEN-ALDER-001", L"ALDER,BIRCH" });
}
#endif

// After the revocation a new activation must find no class object.
inline bool CheckRevoked(SessionStatusSelfTestLog log)
{
    CComPtr<IWorkshopSessionStatus> status;
    const HRESULT hr = status.CoCreateInstance(__uuidof(WorkshopSessionStatus), nullptr, CLSCTX_INPROC_SERVER);
    return Report(log, hr == REGDB_E_CLASSNOTREG,
        L"com selftest after revoke activation hr=0x80040154 class not registered", L"after revoke activation", hr);
}

}
