#pragma once

#include <atlbase.h>
#include <atlsafe.h>
#include <cwchar>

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

// Activates the service as a native client does and writes the outcome to the sink.
inline bool CheckActivation(SessionStatusSelfTestLog log, CComPtr<IWorkshopSessionStatus>& status)
{
    const HRESULT hr = status.CoCreateInstance(__uuidof(WorkshopSessionStatus), nullptr, CLSCTX_INPROC_SERVER);

    wchar_t line[96] = {};
    swprintf_s(line,
        SUCCEEDED(hr) ? L"com selftest activation hr=0x%08lX" : L"com selftest activation failed hr=0x%08lX",
        static_cast<unsigned long>(hr));
    log(SUCCEEDED(hr) ? 0 : 2, line);
    return SUCCEEDED(hr);
}

// Calls all four operations and compares the answers with those of the shipped session source.
inline bool CheckShippedSource(SessionStatusSelfTestLog log)
{
    CComPtr<IWorkshopSessionStatus> status;
    if (!CheckActivation(log, status))
    {
        return false;
    }

    long state = -1;
    HRESULT hr = status->GetState(&state);
    bool passed = Report(log, hr == S_OK && state == 0,
        L"com selftest GetState hr=0x00000000 state=No company", L"GetState", hr);

    CComBSTR code;
    CComBSTR displayName;
    hr = status->GetActiveCompany(&code, &displayName);
    passed = Report(log, hr == S_OK && code.Length() == 0 && displayName.Length() == 0,
        L"com selftest GetActiveCompany hr=0x00000000 code=\"\" displayName=\"\"", L"GetActiveCompany", hr) && passed;

    CComBSTR token;
    hr = status->GetSessionId(&token);
    passed = Report(log, hr == S_OK && token.Length() == 0,
        L"com selftest GetSessionId hr=0x00000000 token=empty", L"GetSessionId", hr) && passed;

    SAFEARRAY* raw = nullptr;
    hr = status->ListCompanies(&raw);
    CComSafeArray<BSTR> codes;
    if (raw != nullptr)
    {
        codes.Attach(raw);
    }
    return Report(log, hr == E_NOTIMPL,
        L"com selftest ListCompanies hr=0x80004001 not implemented", L"ListCompanies", hr) && passed;
}

// After the revocation a new activation must find no class object.
inline bool CheckRevoked(SessionStatusSelfTestLog log)
{
    CComPtr<IWorkshopSessionStatus> status;
    const HRESULT hr = status.CoCreateInstance(__uuidof(WorkshopSessionStatus), nullptr, CLSCTX_INPROC_SERVER);
    return Report(log, hr == REGDB_E_CLASSNOTREG,
        L"com selftest after revoke activation hr=0x80040154 class not registered", L"after revoke activation", hr);
}

}
