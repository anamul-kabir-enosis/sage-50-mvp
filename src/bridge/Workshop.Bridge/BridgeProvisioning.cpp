#include "pch.h"
#include "NativeCallbacks.h"
#include "interop/Provisioning.h"
#include <vcclr.h>
#include <msclr/marshal_cppstd.h>
#include <string>

#using <System.dll>

namespace Workshop
{
namespace Bridge
{

using namespace System;
using namespace System::Runtime::InteropServices;
using namespace Workshop::Core::Company;
using namespace Workshop::Data::Provisioning;

ref class ProvisionProgressRelay : IProvisionProgress
{
public:
    ProvisionProgressRelay(IntPtr callback, IntPtr context)
        : m_callback(callback), m_context(context)
    {
    }

    virtual void Report(String^ step)
    {
        if (m_callback == IntPtr::Zero)
        {
            return;
        }
        String^ safeStep = step != nullptr ? step : String::Empty;
        std::wstring text = msclr::interop::marshal_as<std::wstring>(safeStep);
        WsProvisionProgressFn callback = reinterpret_cast<WsProvisionProgressFn>(m_callback.ToPointer());
        callback(text.c_str(), m_context.ToPointer());
    }

private:
    IntPtr m_callback;
    IntPtr m_context;
};

static String^ ToManagedText(const wchar_t* text)
{
    return text != nullptr ? gcnew String(text) : nullptr;
}

static Guid ToManagedGuid(const GUID& value)
{
    array<Byte>^ bytes = gcnew array<Byte>(16);
    Marshal::Copy(IntPtr(const_cast<GUID*>(&value)), bytes, 0, 16);
    return Guid(bytes);
}

static void CopyGuid(Guid value, GUID* target)
{
    array<Byte>^ bytes = value.ToByteArray();
    Marshal::Copy(bytes, 0, IntPtr(target), 16);
}

}
}

extern "C" WSA_BRIDGE_API long WsBridge_ProvisionCompany(
    const WsProvisionRequest* request,
    WsProvisionProgressFn progress,
    void* progressContext,
    WsProvisionResult* out)
{
    using namespace System;
    using namespace Workshop::Bridge;
    using namespace Workshop::Core::Company;
    using namespace Workshop::Data::Provisioning;

    if (request == nullptr || out == nullptr)
    {
        return static_cast<long>(E_POINTER);
    }
    if (request->structSize != static_cast<unsigned>(sizeof(WsProvisionRequest))
        || out->structSize != static_cast<unsigned>(sizeof(WsProvisionResult)))
    {
        return static_cast<long>(E_INVALIDARG);
    }

    out->succeeded = 0;
    out->category = 0;
    out->schemaVersion = 0;
    ZeroMemory(&out->operationId, sizeof(GUID));
    ZeroMemory(&out->companyId, sizeof(GUID));
    out->message[0] = L'\0';

    try
    {
        ProvisionRequest^ managed = gcnew ProvisionRequest(
            ToManagedText(request->displayName),
            ToManagedText(request->code),
            ToManagedText(request->firstPostingDate),
            ToManagedGuid(request->sessionToken).ToString("D"));
        ProvisionProgressRelay^ relay = gcnew ProvisionProgressRelay(
            IntPtr(reinterpret_cast<void*>(progress)),
            IntPtr(progressContext));

        ProvisionResult^ outcome = ProvisioningEntry::Provision(managed, relay, gcnew UnconfiguredSessionTokens());

        out->succeeded = outcome->IsSuccess ? 1 : 0;
        out->category = outcome->Category.HasValue ? ProvisionResultMapping::BridgeCode(outcome->Category.Value) : 0;
        CopyGuid(outcome->OperationId, &out->operationId);
        CopyGuid(outcome->CompanyId.GetValueOrDefault(), &out->companyId);
        out->schemaVersion = outcome->SchemaVersion.GetValueOrDefault();
        String^ safeMessage = outcome->Message != nullptr ? outcome->Message : String::Empty;
        std::wstring message = msclr::interop::marshal_as<std::wstring>(safeMessage);
        wcsncpy_s(out->message, 1025, message.c_str(), wsa::interop::kMaxMessage);
        return wsa::interop::kSuccess;
    }
    catch (Exception^)
    {
        wcscpy_s(out->message, 1025, wsa::interop::UnexpectedMessage());
        WsBridge_Log(2, L"provisioning call did not complete");
        return wsa::interop::kUnexpected;
    }
}
