#pragma once

#include <atlbase.h>
#include <cwchar>

#include "WorkshopSessionCom.h"

typedef void (*SessionStatusSelfTestLog)(int level, const wchar_t* text); // 0 info, 1 warn, 2 error

namespace SessionStatusSelfTest
{

// Activates the service as a native client does and writes the outcome to the sink.
inline bool CheckActivation(SessionStatusSelfTestLog log)
{
    CComPtr<IWorkshopSessionStatus> status;
    const HRESULT hr = status.CoCreateInstance(__uuidof(WorkshopSessionStatus), nullptr, CLSCTX_INPROC_SERVER);

    wchar_t line[96] = {};
    swprintf_s(line,
        SUCCEEDED(hr) ? L"com selftest activation hr=0x%08lX" : L"com selftest activation failed hr=0x%08lX",
        static_cast<unsigned long>(hr));
    log(SUCCEEDED(hr) ? 0 : 2, line);
    return SUCCEEDED(hr);
}

}
