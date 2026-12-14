#include "pch.h"
#include "MainFrm.h"
#include "CommandHandlers.h"
#include "ShellCallbacks.h"
#include "ShellNotifier.h"
#include "resource.h"

BEGIN_MESSAGE_MAP(MainFrame, CFrameWnd)
    ON_WM_CLOSE()
    ON_WM_DESTROY()
    ON_COMMAND(ID_COMPANY_EXIT, &MainFrame::OnCompanyExit)
#ifdef _DEBUG
    ON_COMMAND(ID_DIAG_HELLO, &MainFrame::OnDiagHello)
    ON_COMMAND(ID_DIAG_INJECT_ERROR, &MainFrame::OnDiagInjectError)
    ON_COMMAND(ID_DIAG_INJECT_NATIVE_EXCEPTION, &MainFrame::OnDiagInjectNativeException)
    ON_COMMAND(ID_DIAG_SELFTEST, &MainFrame::OnDiagSelfTest)
    ON_COMMAND(ID_DIAG_SESSION_COUNTERS, &MainFrame::OnDiagSessionCounters)
#endif
    ON_COMMAND_RANGE(ID_COMPANY_CREATE, ID_LISTS_SALES_INVOICES, &MainFrame::OnStubCommand)
    ON_UPDATE_COMMAND_UI_RANGE(ID_COMPANY_SESSION_STATUS, ID_COMPANY_EXIT, &MainFrame::OnUpdateExit)
    ON_UPDATE_COMMAND_UI_RANGE(ID_COMPANY_CREATE, ID_LISTS_SALES_INVOICES, &MainFrame::OnUpdateCommand)
END_MESSAGE_MAP()
MainFrame::MainFrame(bool quitOnClose)
    : m_quitOnClose(quitOnClose)
{
}

BOOL MainFrame::Open()
{
    if (!LoadFrame(IDR_MAINFRAME, WS_OVERLAPPEDWINDOW, nullptr, nullptr))
    {
        return FALSE;
    }
    SetWindowText(L"Workshop Accounting \u2014 No company");

    static const UINT indicators[] = { ID_SEPARATOR };
    if (!m_statusBar.Create(this, WS_CHILD | WS_VISIBLE | CBRS_BOTTOM, AFX_IDW_STATUS_BAR) ||
        !m_statusBar.SetIndicators(indicators, 1))
    {
        return FALSE;
    }
    m_statusBar.SetPaneInfo(0, ID_SEPARATOR, SBPS_STRETCH, 0);
    m_statusBar.SetPaneText(0, L"No company");
    RecalcLayout();

    ShowWindow(SW_SHOW);
    UpdateWindow();
    wsa::shell::LogLine(0, L"[trace] CP04 MainFrame::Open");
    wsa::shell::LogLine(0, L"main-window-shown");
    return TRUE;
}

void MainFrame::OnClose()
{
    wsa::shell::LogLine(0, L"[trace] CP11 MainFrame::OnClose");
    wsa::shell::CloseAllViews();
    CFrameWnd::OnClose();
}

void MainFrame::OnDestroy()
{
    CFrameWnd::OnDestroy();
    if (m_quitOnClose)
    {
        PostQuitMessage(0);
    }
}

void MainFrame::OnCompanyExit()
{
    PostMessage(WM_CLOSE);
}

void MainFrame::OnStubCommand(UINT id)
{
    std::size_t count = 0;
    const wsa::shell::cmd::StubCommand* table = wsa::shell::cmd::StubCommandTable(&count);
    for (std::size_t i = 0; i < count; ++i)
    {
        if (table[i].id == id)
        {
            wsa::shell::MessageBoxNotifier notifier;
            table[i].handler(notifier);
            return;
        }
    }
}

void MainFrame::OnUpdateExit(CCmdUI* pCmdUI)
{
    pCmdUI->Enable(TRUE);
}

void MainFrame::OnUpdateCommand(CCmdUI* pCmdUI)
{
    pCmdUI->Enable(m_session.IsReady());
}

int ShellRunFrame()
{
    MainFrame* frame = new MainFrame(true);
    if (!frame->Open())
    {
        delete frame;
        return 1;
    }

    MSG msg;
    while (::GetMessage(&msg, nullptr, 0, 0) > 0)
    {
        ::TranslateMessage(&msg);
        ::DispatchMessage(&msg);
    }
    return static_cast<int>(msg.wParam);
}

void MainFrame::GetMessageString(UINT nID, CString& rMessage) const
{
    if (nID == AFX_IDS_IDLEMESSAGE)
    {
        rMessage = L"No company";
        return;
    }
    CFrameWnd::GetMessageString(nID, rMessage);
}
