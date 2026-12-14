#include "pch.h"

#include "com/SessionStatusCommand.h"
#include "UserMessage.h"

using namespace Microsoft::VisualStudio::CppUnitTestFramework;

namespace Workshop
{
namespace Native
{
namespace Shell
{

namespace
{

class RecordingNotifier : public wsa::shell::IUserNotifier
{
public:
    void Show(const wchar_t* text) override
    {
        messages.push_back(text == nullptr ? std::wstring() : std::wstring(text));
    }

    std::vector<std::wstring> messages;
};

// Service double that lives on the stack of a test; it counts references and never deletes itself.
class FakeSessionStatus : public IWorkshopSessionStatus
{
public:
    STDMETHODIMP QueryInterface(REFIID iid, void** object) override
    {
        if (iid == __uuidof(IUnknown) || iid == __uuidof(IWorkshopSessionStatus))
        {
            *object = static_cast<IWorkshopSessionStatus*>(this);
            AddRef();
            return S_OK;
        }
        *object = nullptr;
        return E_NOINTERFACE;
    }

    STDMETHODIMP_(ULONG) AddRef() override
    {
        return ++references;
    }

    STDMETHODIMP_(ULONG) Release() override
    {
        return --references;
    }

    STDMETHODIMP GetState(long* value) override
    {
        *value = state;
        return stateResult;
    }

    STDMETHODIMP GetActiveCompany(BSTR* code, BSTR* displayName) override
    {
        *code = ::SysAllocString(companyCode.c_str());
        *displayName = ::SysAllocString(companyName.c_str());
        return companyResult;
    }

    STDMETHODIMP GetSessionId(BSTR* token) override
    {
        *token = ::SysAllocString(sessionToken.c_str());
        return tokenResult;
    }

    STDMETHODIMP ListCompanies(SAFEARRAY** codes) override
    {
        *codes = nullptr;
        return E_NOTIMPL;
    }

    long state = 0;
    std::wstring companyCode;
    std::wstring companyName;
    std::wstring sessionToken;
    HRESULT stateResult = S_OK;
    HRESULT companyResult = S_OK;
    HRESULT tokenResult = S_OK;
    ULONG references = 0;
};

// The activator is a plain function pointer, so the double of a test is handed over here.
FakeSessionStatus* g_service = nullptr;

HRESULT ActivateFake(IWorkshopSessionStatus** status)
{
    *status = g_service;
    g_service->AddRef();
    return S_OK;
}

void SetAlderSession(FakeSessionStatus& service, long state)
{
    service.state = state;
    service.companyCode = L"ALDER";
    service.companyName = L"Alder Workshop";
    service.sessionToken = L"TOKEN-ALDER-001";
}

// Runs the command against the double and returns what it showed.
std::vector<std::wstring> RunCommand(FakeSessionStatus& service)
{
    RecordingNotifier notifier;
    g_service = &service;

    CmdSession::OnSessionStatus(notifier, &ActivateFake);

    g_service = nullptr;
    return notifier.messages;
}

HRESULT ActivateClassNotRegistered(IWorkshopSessionStatus** status)
{
    *status = nullptr;
    return REGDB_E_CLASSNOTREG;
}

HRESULT ActivateAccessDenied(IWorkshopSessionStatus** status)
{
    *status = nullptr;
    return E_ACCESSDENIED;
}

}

TEST_CLASS(SessionStatusCommandTests)
{
public:
    BEGIN_TEST_METHOD_ATTRIBUTE(OnSessionStatus_ClassNotRegistered_ShowsNotAvailableWithRestartAdvice)
        TEST_METHOD_ATTRIBUTE(L"TestCategory", L"Unit")
        TEST_METHOD_ATTRIBUTE(L"Scenario", L"US1-AC2")
    END_TEST_METHOD_ATTRIBUTE()
    TEST_METHOD(OnSessionStatus_ClassNotRegistered_ShowsNotAvailableWithRestartAdvice)
    {
        RecordingNotifier notifier;

        CmdSession::OnSessionStatus(notifier, &ActivateClassNotRegistered);

        Assert::AreEqual(static_cast<size_t>(1), notifier.messages.size(), L"RED: an unregistered service must show one message");
        Assert::AreEqual(
            std::wstring(L"The session-status service is not available (error 0x80040154).\n"
                         L"Restart the application with the service registered."),
            notifier.messages[0],
            L"RED: wrong text for an unregistered service");
    }

    BEGIN_TEST_METHOD_ATTRIBUTE(OnSessionStatus_OtherActivationFailure_ShowsNotAvailableWithCodeOnly)
        TEST_METHOD_ATTRIBUTE(L"TestCategory", L"Unit")
        TEST_METHOD_ATTRIBUTE(L"Scenario", L"FR-006")
    END_TEST_METHOD_ATTRIBUTE()
    TEST_METHOD(OnSessionStatus_OtherActivationFailure_ShowsNotAvailableWithCodeOnly)
    {
        RecordingNotifier notifier;

        CmdSession::OnSessionStatus(notifier, &ActivateAccessDenied);

        Assert::AreEqual(static_cast<size_t>(1), notifier.messages.size(), L"RED: a failed activation must show one message");
        Assert::AreEqual(
            std::wstring(L"The session-status service is not available (error 0x80070005)."),
            notifier.messages[0],
            L"RED: wrong text for a failed activation");
    }

    BEGIN_TEST_METHOD_ATTRIBUTE(OnSessionStatus_ReadyWithCompany_ShowsStateCompanyAndToken)
        TEST_METHOD_ATTRIBUTE(L"TestCategory", L"Unit")
        TEST_METHOD_ATTRIBUTE(L"Scenario", L"US2-AC1")
    END_TEST_METHOD_ATTRIBUTE()
    TEST_METHOD(OnSessionStatus_ReadyWithCompany_ShowsStateCompanyAndToken)
    {
        FakeSessionStatus service;
        SetAlderSession(service, 2);

        const std::vector<std::wstring> messages = RunCommand(service);

        Assert::AreEqual(static_cast<size_t>(1), messages.size(), L"RED: a ready session must show one message");
        Assert::AreEqual(
            std::wstring(L"Session status: Ready\nCompany: ALDER — Alder Workshop\nSession token: TOKEN-ALDER-001"),
            messages[0],
            L"RED: wrong text for a ready session");
        Assert::AreEqual(0ul, service.references, L"the instance was not released");
    }

    BEGIN_TEST_METHOD_ATTRIBUTE(OnSessionStatus_TransitionalStateWithoutCompany_ShowsStateNameOnly)
        TEST_METHOD_ATTRIBUTE(L"TestCategory", L"Unit")
        TEST_METHOD_ATTRIBUTE(L"Scenario", L"US2-AC2")
    END_TEST_METHOD_ATTRIBUTE()
    TEST_METHOD(OnSessionStatus_TransitionalStateWithoutCompany_ShowsStateNameOnly)
    {
        const struct
        {
            long state;
            const wchar_t* text;
        } cases[] = {
            { 1, L"Session status: Opening" },
            { 3, L"Session status: Closing" },
        };

        for (const auto& item : cases)
        {
            FakeSessionStatus service;
            service.state = item.state;

            const std::vector<std::wstring> messages = RunCommand(service);

            Assert::AreEqual(static_cast<size_t>(1), messages.size(), L"RED: a transitional state must show one message");
            Assert::AreEqual(std::wstring(item.text), messages[0], L"RED: wrong text for a transitional state");
        }
    }

    BEGIN_TEST_METHOD_ATTRIBUTE(OnSessionStatus_AnyCallFails_ShowsOnlyReadErrorWithCode)
        TEST_METHOD_ATTRIBUTE(L"TestCategory", L"Unit")
        TEST_METHOD_ATTRIBUTE(L"Scenario", L"US2-AC5")
    END_TEST_METHOD_ATTRIBUTE()
    TEST_METHOD(OnSessionStatus_AnyCallFails_ShowsOnlyReadErrorWithCode)
    {
        HRESULT FakeSessionStatus::*const calls[] = {
            &FakeSessionStatus::stateResult,
            &FakeSessionStatus::companyResult,
            &FakeSessionStatus::tokenResult,
        };

        for (const auto call : calls)
        {
            FakeSessionStatus service;
            SetAlderSession(service, 2);
            service.*call = E_FAIL;

            const std::vector<std::wstring> messages = RunCommand(service);

            Assert::AreEqual(static_cast<size_t>(1), messages.size(), L"RED: a failed call must show one message");
            Assert::AreEqual(
                std::wstring(L"The session status could not be read from the session-status service (error 0x80004005)."),
                messages[0],
                L"RED: wrong text for a failed call");
            Assert::AreEqual(0ul, service.references, L"the instance was not released");
        }
    }

    BEGIN_TEST_METHOD_ATTRIBUTE(OnSessionStatus_ClosingWithCompany_ShowsStateCompanyAndToken)
        TEST_METHOD_ATTRIBUTE(L"TestCategory", L"Unit")
        TEST_METHOD_ATTRIBUTE(L"Scenario", L"US2-AC6")
    END_TEST_METHOD_ATTRIBUTE()
    TEST_METHOD(OnSessionStatus_ClosingWithCompany_ShowsStateCompanyAndToken)
    {
        FakeSessionStatus service;
        SetAlderSession(service, 3);

        const std::vector<std::wstring> messages = RunCommand(service);

        Assert::AreEqual(static_cast<size_t>(1), messages.size(), L"RED: a closing session must show one message");
        Assert::AreEqual(
            std::wstring(L"Session status: Closing\nCompany: ALDER — Alder Workshop\nSession token: TOKEN-ALDER-001"),
            messages[0],
            L"RED: wrong text for a closing session");
    }

    BEGIN_TEST_METHOD_ATTRIBUTE(OnSessionStatus_UnknownState_ShowsNumber)
        TEST_METHOD_ATTRIBUTE(L"TestCategory", L"Unit")
        TEST_METHOD_ATTRIBUTE(L"Scenario", L"FR-005")
    END_TEST_METHOD_ATTRIBUTE()
    TEST_METHOD(OnSessionStatus_UnknownState_ShowsNumber)
    {
        FakeSessionStatus service;
        service.state = 7;

        const std::vector<std::wstring> messages = RunCommand(service);

        Assert::AreEqual(static_cast<size_t>(1), messages.size(), L"RED: an unknown state must show one message");
        Assert::AreEqual(std::wstring(L"Session status: Unknown (7)"), messages[0], L"RED: wrong text for an unknown state");
    }
};

}
}
}
