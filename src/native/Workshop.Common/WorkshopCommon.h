#pragma once

#ifdef WSA_BRIDGE_EXPORTS
#define WSA_BRIDGE_API __declspec(dllexport)
#else
#define WSA_BRIDGE_API __declspec(dllimport)
#endif

#ifdef WSA_POSTING_EXPORTS
#define WSA_POSTING_API __declspec(dllexport)
#else
#define WSA_POSTING_API __declspec(dllimport)
#endif

#ifdef WSA_TASKS_EXPORTS
#define WSA_TASKS_API __declspec(dllexport)
#else
#define WSA_TASKS_API __declspec(dllimport)
#endif

#ifdef WSA_SHELL_EXPORTS
#define WSA_SHELL_API __declspec(dllexport)
#else
#define WSA_SHELL_API __declspec(dllimport)
#endif

namespace wsa
{
}
