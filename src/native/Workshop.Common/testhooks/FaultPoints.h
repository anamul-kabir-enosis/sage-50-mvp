#pragma once

// Fault points of test builds; nothing here exists without WSA_TEST_HOOKS.
#ifdef WSA_TEST_HOOKS

#include <windows.h>

#include <climits>
#include <cstring>
#include <string>

namespace wsa
{
namespace testhooks
{

constexpr long kInjectedFaultCode = 9001;

namespace detail
{

constexpr DWORD kBlockMilliseconds = 30000;

enum class Action { None, Fail, Delay, Block };

struct Fault
{
    Action action = Action::None;
    DWORD milliseconds = 0;
    std::wstring eventName;
    std::wstring text;
};

inline bool IsKnownPoint(const std::wstring& name)
{
    static const wchar_t* const kNames[] =
    {
        L"provision.after_create_db",
        L"provision.before_ready",
        L"posting.after_stock_write",
        L"posting.before_commit",
        L"item.before_commit",
        L"open.after_native_connect",
        L"open.after_managed_connect",
        L"close.during_critical_write",
        L"diag.selftest",
        L"provision.migrate",
        L"provision.validate",
        L"provision.reserve_barrier",
        L"provision.catalog_refusal",
    };
    for (const wchar_t* known : kNames)
    {
        if (name == known)
        {
            return true;
        }
    }
    return false;
}

inline std::wstring ReadSetting()
{
    std::wstring value;
    DWORD size = ::GetEnvironmentVariableW(L"WSA_FAULTS", nullptr, 0);
    while (size > value.size())
    {
        value.resize(size);
        size = ::GetEnvironmentVariableW(L"WSA_FAULTS", &value[0], static_cast<DWORD>(value.size()));
    }
    value.resize(size);
    return value;
}

inline std::wstring Trim(const std::wstring& text)
{
    const wchar_t* const spaces = L" \t\r\n";
    const size_t first = text.find_first_not_of(spaces);
    if (first == std::wstring::npos)
    {
        return std::wstring();
    }
    return text.substr(first, text.find_last_not_of(spaces) - first + 1);
}

// Digits only, at most INT_MAX, as the managed side reads it.
inline bool ParseMilliseconds(const std::wstring& text, DWORD* milliseconds)
{
    if (text.empty())
    {
        return false;
    }
    unsigned long long value = 0;
    for (const wchar_t digit : text)
    {
        if (digit < L'0' || digit > L'9')
        {
            return false;
        }
        value = value * 10 + static_cast<unsigned long long>(digit - L'0');
        if (value > INT_MAX)
        {
            return false;
        }
    }
    *milliseconds = static_cast<DWORD>(value);
    return true;
}

// Leaves fault unchanged when the action is not valid.
inline void ParseAction(const std::wstring& text, Fault* fault)
{
    Fault parsed;
    parsed.text = text;
    if (text == L"fail")
    {
        parsed.action = Action::Fail;
    }
    else if (text.compare(0, 6, L"delay:") == 0 && ParseMilliseconds(text.substr(6), &parsed.milliseconds))
    {
        parsed.action = Action::Delay;
    }
    else if (text.compare(0, 6, L"block:") == 0 && text.size() > 6)
    {
        parsed.action = Action::Block;
        parsed.eventName = text.substr(6);
    }
    else
    {
        return;
    }
    *fault = parsed;
}

// The last valid entry of the point wins.
inline Fault FindFault(const std::wstring& point)
{
    Fault fault;
    if (!IsKnownPoint(point))
    {
        return fault;
    }
    const std::wstring setting = ReadSetting();
    size_t start = 0;
    while (start <= setting.size())
    {
        size_t end = setting.find(L',', start);
        if (end == std::wstring::npos)
        {
            end = setting.size();
        }
        const std::wstring entry = Trim(setting.substr(start, end - start));
        const size_t colon = entry.find(L':');
        if (colon != std::wstring::npos && entry.compare(0, colon, point) == 0)
        {
            ParseAction(entry.substr(colon + 1), &fault);
        }
        start = end + 1;
    }
    return fault;
}

// The application log through the bridge; the debugger output where no bridge is loaded.
inline void Log(int level, const std::wstring& text)
{
    typedef long (__cdecl* BridgeLogFn)(int, const wchar_t*);
    const HMODULE bridge = ::GetModuleHandleW(L"Workshop.Bridge.dll");
    const BridgeLogFn log = bridge != nullptr
        ? reinterpret_cast<BridgeLogFn>(::GetProcAddress(bridge, "WsBridge_Log")) : nullptr;
    if (log != nullptr && log(level, text.c_str()) == 0)
    {
        return;
    }
    ::OutputDebugStringW((text + L"\n").c_str());
}

// False when the event does not exist or is not signalled in time.
inline bool WaitForRelease(const std::wstring& eventName)
{
    const HANDLE release = ::OpenEventW(SYNCHRONIZE, FALSE, eventName.c_str());
    if (release == nullptr)
    {
        ::Sleep(kBlockMilliseconds);
        return false;
    }
    const bool signalled = ::WaitForSingleObject(release, kBlockMilliseconds) == WAIT_OBJECT_0;
    ::CloseHandle(release);
    return signalled;
}

}

// Returns 0, or kInjectedFaultCode when a fault is injected at the named point. No exception leaves it.
inline long Reach(const char* point) noexcept
{
    try
    {
        if (point == nullptr)
        {
            return 0;
        }
        // Point names are ASCII.
        const std::wstring name(point, point + std::strlen(point));
        const detail::Fault fault = detail::FindFault(name);
        if (fault.action == detail::Action::None)
        {
            return 0;
        }

        const std::wstring prefix = L"fault " + name + L" side=native";
        detail::Log(0, prefix + L" action=" + fault.text + L" reached");

        bool failed = fault.action == detail::Action::Fail;
        if (fault.action == detail::Action::Delay)
        {
            ::Sleep(fault.milliseconds);
        }
        else if (fault.action == detail::Action::Block)
        {
            failed = !detail::WaitForRelease(fault.eventName);
        }
        if (fault.action != detail::Action::Fail)
        {
            detail::Log(0, prefix + L" left");
        }
        if (!failed)
        {
            return 0;
        }
        detail::Log(1, prefix + L" code=9001");
        return kInjectedFaultCode;
    }
    catch (...)
    {
        return 0;
    }
}

}
}

#define WSA_FAULT_POINT(name) ::wsa::testhooks::Reach(name)

#else

#define WSA_FAULT_POINT(name) (0L)

#endif
