#include "pch.h"
#include "NativeCallbacks.h"
#include "interop/ErrorGuard.h"

#pragma managed(push, off)
namespace
{
WsNativeCallbacks g_callbacks = {};
bool g_registered = false;
bool g_selfTest = false;
}

extern "C" long WsBridge_RegisterNativeCallbacks(const WsNativeCallbacks* table)
{
    if (table == nullptr || table->structSize < sizeof(WsNativeCallbacks))
    {
        return wsa::interop::kUnexpected;
    }
    g_callbacks = *table;
    g_registered = true;
    return 0;
}

const WsNativeCallbacks* WsBridge_GetNativeCallbacks()
{
    return g_registered ? &g_callbacks : nullptr;
}

void WsBridge_SetSelfTest(bool selfTest)
{
    g_selfTest = selfTest;
}

bool WsBridge_IsSelfTest()
{
    return g_selfTest;
}
void WsBridge_ReportError(const WsResult* error)
{
    if (!g_registered || g_callbacks.ReportError == nullptr || error == nullptr)
    {
        return;
    }
    WsResult guarded = {};
    std::wstring detail;
    wsa::interop::GuardCall([error] { g_callbacks.ReportError(g_callbacks.context, error); }, &guarded, &detail);
}

long WsBridge_RunTaskGuarded(const WsNativeCallbacks* callbacks, const WsTaskRequest* request, WsResult* out)
{
    if (callbacks == nullptr || callbacks->RunTask == nullptr || out == nullptr)
    {
        return wsa::interop::kUnexpected;
    }
    std::wstring detail;
    wsa::interop::GuardCall([callbacks, request, out] { callbacks->RunTask(callbacks->context, request, out); }, out, &detail);
    return 0;
}
#pragma managed(pop)

bool WsBridge_IsSelfTest();

namespace Workshop
{
namespace Bridge
{

using namespace System;
using namespace System::Runtime::InteropServices;
using namespace Workshop::Contracts::Interop;

ref class NativeTaskInvoker sealed : INativeTaskInvoker
{
public:
    virtual void Run(TaskRequest^ request)
    {
        WsBridge_Log(0, L"[trace] CP09 NativeTaskInvoker::Run");
        const WsNativeCallbacks* callbacks = WsBridge_GetNativeCallbacks();
        if (callbacks == nullptr || callbacks->RunTask == nullptr)
        {
            throw gcnew InteropException(ErrorCodes::Unexpected, ErrorCodes::UnexpectedMessage);
        }

        WsTaskRequest native = {};
        native.structSize = sizeof(WsTaskRequest);
        native.taskId = static_cast<int>(request->Task);
        native.silent = WsBridge_IsSelfTest() ? 1 : 0;
        CopyGuid(request->SessionToken, &native.sessionToken);
        if (request->InvoiceKey.HasValue)
        {
            native.hasInvoiceKey = 1;
            CopyGuid(request->InvoiceKey.Value, &native.invoiceKey);
        }

        WsResult result = {};
        result.structSize = sizeof(WsResult);
        WsBridge_RunTaskGuarded(callbacks, &native, &result);
        if (result.code != 0)
        {
            throw gcnew InteropException(result.code, gcnew String(result.message));
        }
    }

private:
    static void CopyGuid(Guid value, GUID* target)
    {
        array<Byte>^ bytes = value.ToByteArray();
        pin_ptr<Byte> pinned = &bytes[0];
        memcpy(target, pinned, sizeof(GUID));
    }
};

}
}

void* WsBridge_GetTaskInvokerHandle()
{
    static void* handle = nullptr;
    if (handle == nullptr)
    {
        System::Runtime::InteropServices::GCHandle gc = System::Runtime::InteropServices::GCHandle::Alloc(gcnew Workshop::Bridge::NativeTaskInvoker());
        handle = System::Runtime::InteropServices::GCHandle::ToIntPtr(gc).ToPointer();
    }
    return handle;
}
