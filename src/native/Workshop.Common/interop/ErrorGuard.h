#pragma once

#pragma managed(push, off)
#include <exception>
#include <string>
#include <type_traits>
#include <windows.h>
#include "InteropTypes.h"
#include "ResultTranslation.h"

namespace wsa
{
namespace interop
{
namespace impl
{

inline std::wstring Widen(const char* text)
{
    if (text == nullptr || text[0] == '\0')
    {
        return std::wstring();
    }
    int n = ::MultiByteToWideChar(CP_ACP, 0, text, -1, nullptr, 0);
    if (n <= 1)
    {
        return std::wstring();
    }
    std::wstring wide(static_cast<std::size_t>(n), L'\0');
    ::MultiByteToWideChar(CP_ACP, 0, text, -1, &wide[0], n);
    wide.resize(static_cast<std::size_t>(n - 1));
    return wide;
}

template <class Fn>
struct CppCall
{
    Fn* fn;
    std::wstring* detail;
    bool escaped;

    static void Run(void* p)
    {
        CppCall* self = static_cast<CppCall*>(p);
        try
        {
            (*self->fn)();
        }
        catch (const std::exception& e)
        {
            self->escaped = true;
            if (self->detail != nullptr)
            {
                *self->detail = Widen(e.what());
            }
        }
        catch (...)
        {
            self->escaped = true;
            if (self->detail != nullptr)
            {
                *self->detail = L"unknown C++ exception";
            }
        }
    }
};

inline int RecordSehCode(unsigned long code, unsigned long* out)
{
    *out = code;
    return EXCEPTION_EXECUTE_HANDLER;
}

// No object with a destructor lives here, so __try is legal; the C++ catch is in CppCall::Run.
inline bool RunUnderSeh(void (*inner)(void*), void* context, unsigned long* sehCode)
{
    __try
    {
        inner(context);
        return true;
    }
    __except (RecordSehCode(GetExceptionCode(), sehCode))
    {
        return false;
    }
}

}

// Runs fn; any C++ or structured exception that escapes becomes code 9000 with the generic message, and the cause goes to detail.
template <class Fn>
void GuardCall(Fn&& fn, WsResult* out, std::wstring* detail)
{
    typedef typename std::remove_reference<Fn>::type Callable;
    MakeResult(out, kSuccess, nullptr);
    impl::CppCall<Callable> call = { &fn, detail, false };
    unsigned long sehCode = 0;
    bool completed = impl::RunUnderSeh(&impl::CppCall<Callable>::Run, &call, &sehCode);
    if (!completed)
    {
        if (detail != nullptr)
        {
            wchar_t text[64];
            swprintf_s(text, L"structured exception 0x%08lX", sehCode);
            *detail = text;
        }
        MakeResult(out, kUnexpected, UnexpectedMessage());
    }
    else if (call.escaped)
    {
        MakeResult(out, kUnexpected, UnexpectedMessage());
    }
}

}
}
#pragma managed(pop)
