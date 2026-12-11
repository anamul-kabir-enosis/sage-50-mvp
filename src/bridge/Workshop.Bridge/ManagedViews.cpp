#include "pch.h"
#include "ManagedViews.h"
#include "NativeCallbacks.h"
#include <vcclr.h>

#pragma managed(push, off)
// Skeleton (T105): returns the code without converting the message; replaced by T100.
extern "C" long WsBridge_RoundTripResult(long code, const wchar_t* messageOrNull, WsResult* out)
{
    (void)messageOrNull;
    if (out == nullptr)
    {
        return static_cast<long>(E_POINTER);
    }
    out->structSize = sizeof(WsResult);
    out->code = code;
    out->message[0] = L'\0';
    return 0;
}
#pragma managed(pop)

#using <System.dll>
#using <System.Windows.Forms.dll>

namespace Workshop
{
namespace Bridge
{

using namespace System;
using namespace System::Collections::Generic;
using namespace System::Runtime::InteropServices;
using namespace Workshop::Contracts::Interop;

ref class ViewHost abstract sealed
{
public:
    static IViewFactory^ Factory;
    static IDiagnostics^ Diagnostics;

    static Dictionary<int, IManagedView^>^ Table()
    {
        if (s_views == nullptr)
        {
            s_views = gcnew Dictionary<int, IManagedView^>();
        }
        return s_views;
    }

    static void Log(int level, String^ text)
    {
        pin_ptr<const wchar_t> chars = PtrToStringChars(text);
        WsBridge_Log(level, chars);
    }

    static void Fill(WsResult* out, int code, String^ message)
    {
        out->structSize = sizeof(WsResult);
        out->code = code;
        if (message == nullptr)
        {
            out->message[0] = L'\0';
            return;
        }
        pin_ptr<const wchar_t> chars = PtrToStringChars(message);
        wcsncpy_s(out->message, chars, _TRUNCATE);
    }

    static void FillFrom(WsResult* out, Exception^ e, int fallbackCode, String^ fallbackMessage)
    {
        InteropException^ interop = dynamic_cast<InteropException^>(e);
        if (interop != nullptr)
        {
            Fill(out, interop->Code, interop->Message);
        }
        else
        {
            Fill(out, fallbackCode, fallbackMessage);
        }
    }

    static Guid ToGuid(const GUID& value)
    {
        array<Byte>^ bytes = gcnew array<Byte>(16);
        Marshal::Copy(IntPtr(const_cast<GUID*>(&value)), bytes, 0, 16);
        return Guid(bytes);
    }

    static INativeTaskInvoker^ Invoker()
    {
        return safe_cast<INativeTaskInvoker^>(GCHandle::FromIntPtr(IntPtr(WsBridge_GetTaskInvokerHandle())).Target);
    }

private:
    static Dictionary<int, IManagedView^>^ s_views;
};

ref class ViewClosedHandler sealed
{
public:
    ViewClosedHandler(int id, IManagedView^ view)
        : m_id(id), m_view(view)
    {
    }

    void OnClosed(Object^, EventArgs^)
    {
        IManagedView^ current;
        if (ViewHost::Table()->TryGetValue(m_id, current) && Object::ReferenceEquals(current, m_view))
        {
            ViewHost::Table()->Remove(m_id);
        }
    }

private:
    int m_id;
    IManagedView^ m_view;
};

}
}

void WsBridge_ConfigureViews(void* viewFactoryHandle, void* diagnosticsHandle)
{
    using namespace System::Runtime::InteropServices;
    Workshop::Bridge::ViewHost::Factory = viewFactoryHandle != nullptr
        ? dynamic_cast<Workshop::Contracts::Interop::IViewFactory^>(GCHandle::FromIntPtr(System::IntPtr(viewFactoryHandle)).Target) : nullptr;
    Workshop::Bridge::ViewHost::Diagnostics = diagnosticsHandle != nullptr
        ? dynamic_cast<Workshop::Contracts::Interop::IDiagnostics^>(GCHandle::FromIntPtr(System::IntPtr(diagnosticsHandle)).Target) : nullptr;
}

extern "C" long WsBridge_OpenView(const WsViewRequest* request, WsResult* out)
{
    using namespace System;
    using namespace Workshop::Bridge;
    using namespace Workshop::Contracts::Interop;

    if (request == nullptr || out == nullptr)
    {
        return static_cast<long>(E_POINTER);
    }
    ViewHost::Fill(out, 0, nullptr);
    ViewHost::Log(0, "[trace] CP06 WsBridge_OpenView");
    int id = request->viewId;
    try
    {
        IManagedView^ existing;
        if (ViewHost::Table()->TryGetValue(id, existing))
        {
            existing->Activate();
            return 0;
        }

        IViewFactory^ factory = ViewHost::Factory;
        if (factory == nullptr)
        {
            throw gcnew InteropException(ErrorCodes::ViewOpenFailed, "The view could not be opened.");
        }
        Nullable<Guid> invoiceKey = request->hasInvoiceKey != 0 ? Nullable<Guid>(ViewHost::ToGuid(request->invoiceKey)) : Nullable<Guid>();
        ViewArguments^ arguments = gcnew ViewArguments(ViewHost::ToGuid(request->sessionToken), invoiceKey);
        IManagedView^ view = factory->Create(static_cast<ViewId>(id), arguments, ViewHost::Invoker());
        if (view == nullptr)
        {
            throw gcnew InteropException(ErrorCodes::ViewOpenFailed, "The view could not be opened.");
        }

        ViewHost::Table()[id] = view;
        view->Closed += gcnew EventHandler(gcnew ViewClosedHandler(id, view), &ViewClosedHandler::OnClosed);
        const WsNativeCallbacks* callbacks = WsBridge_GetNativeCallbacks();
        HWND owner = callbacks != nullptr && callbacks->GetMainFrame != nullptr ? callbacks->GetMainFrame(callbacks->context) : nullptr;
        view->Show(IntPtr(owner));
    }
    catch (Exception^ e)
    {
        ViewHost::Table()->Remove(id);
        ViewHost::FillFrom(out, e, ErrorCodes::ViewOpenFailed, "The view could not be opened.");
        ViewHost::Log(2, "open view failed: " + e->GetType()->Name + ": " + e->Message);
    }
    return 0;
}

extern "C" long WsBridge_CloseAllViews(WsResult* out)
{
    using namespace System;
    using namespace Workshop::Bridge;
    using namespace Workshop::Contracts::Interop;

    if (out != nullptr)
    {
        ViewHost::Fill(out, 0, nullptr);
    }
    try
    {
        array<IManagedView^>^ views = gcnew array<IManagedView^>(ViewHost::Table()->Count);
        ViewHost::Table()->Values->CopyTo(views, 0);
        ViewHost::Table()->Clear();
        for each (IManagedView^ view in views)
        {
            try
            {
                view->Close();
            }
            catch (Exception^ e)
            {
                ViewHost::Log(1, "close view failed: " + e->GetType()->Name + ": " + e->Message);
            }
        }
    }
    catch (Exception^ e)
    {
        if (out != nullptr)
        {
            ViewHost::FillFrom(out, e, ErrorCodes::Unexpected, ErrorCodes::UnexpectedMessage);
        }
    }
    return 0;
}

extern "C" long WsBridge_PreTranslateMessage(const MSG* msg, int* handled, WsResult* out)
{
    using namespace System;
    using namespace Workshop::Bridge;
    using namespace Workshop::Contracts::Interop;

    if (msg == nullptr || handled == nullptr)
    {
        return static_cast<long>(E_POINTER);
    }
    *handled = 0;
    if (out != nullptr)
    {
        ViewHost::Fill(out, 0, nullptr);
    }
    try
    {
        if (ViewHost::Table()->Count == 0)
        {
            return 0;
        }
        System::Windows::Forms::Control^ control = System::Windows::Forms::Control::FromChildHandle(IntPtr(msg->hwnd));
        if (control != nullptr)
        {
            System::Windows::Forms::Message message = System::Windows::Forms::Message::Create(
                IntPtr(msg->hwnd), static_cast<int>(msg->message), IntPtr(static_cast<int>(msg->wParam)), IntPtr(static_cast<int>(msg->lParam)));
            if (control->PreProcessMessage(message))
            {
                *handled = 1;
            }
        }
    }
    catch (Exception^ e)
    {
        *handled = 0;
        if (out != nullptr)
        {
            ViewHost::FillFrom(out, e, ErrorCodes::Unexpected, ErrorCodes::UnexpectedMessage);
        }
    }
    return 0;
}

extern "C" long WsBridge_RunDiagnostic(int which, WsResult* out)
{
    using namespace System;
    using namespace Workshop::Bridge;
    using namespace Workshop::Contracts::Interop;

    if (out == nullptr)
    {
        return static_cast<long>(E_POINTER);
    }
    ViewHost::Fill(out, 0, nullptr);
    try
    {
        if (which != 2)
        {
            throw gcnew InteropException(ErrorCodes::Unexpected, ErrorCodes::UnexpectedMessage);
        }
        ViewHost::Invoker()->Run(gcnew TaskRequest(TaskId::ShowMessage, Guid::Empty, Nullable<Guid>()));
    }
    catch (Exception^ e)
    {
        ViewHost::FillFrom(out, e, ErrorCodes::Unexpected, ErrorCodes::UnexpectedMessage);
    }
    return 0;
}
