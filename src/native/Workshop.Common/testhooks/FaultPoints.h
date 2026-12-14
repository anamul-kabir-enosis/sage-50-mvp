#pragma once

namespace wsa
{
namespace testhooks
{

constexpr long kInjectedFaultCode = 9001;

// Returns 0, or kInjectedFaultCode when a fault is injected at the named point.
inline long Reach(const char* point)
{
    static_cast<void>(point);
    return 0;
}

}
}

#ifdef WSA_TEST_HOOKS
#define WSA_FAULT_POINT(name) ::wsa::testhooks::Reach(name)
#else
#define WSA_FAULT_POINT(name) (0L)
#endif
