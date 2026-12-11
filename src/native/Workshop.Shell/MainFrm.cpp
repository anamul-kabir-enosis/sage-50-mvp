#include "pch.h"
#include "MainFrm.h"
#include "CommandHandlers.h"
#include "resource.h"

namespace
{

class MessageBoxNotifier : public wsa::shell::IUserNotifier
{
public:
    void Show(const wchar_t* text) override
    {
        AfxMessageBox(text, MB_OK | MB_ICONINFORMATION);
    }
};

}

BEGIN_MESSAGE_MAP(MainFrame, CFrameWnd)
    ON_WM_DESTROY()
    ON_COMMAND(ID_COMPANY_EXIT, &MainFrame::OnCompanyExit)
    ON_COMMAND_RANGE(ID_COMPANY_CREATE, ID_LISTS_SALES_INVOICES, &MainFrame::OnStubCommand)
    ON_UPDATE_COMMAND_UI(ID_COMPANY_EXIT, &MainFrame::OnUpdateExit)
    ON_UPDATE_COMMAND_UI_RANGE(ID_COMPANY_CREATE, ID_LISTS_SALES_INVOICES, &MainFrame::OnUpdateCommand)
END_MESSAGE_MAP()

MainFrame::MainFrame(bool quitOnClose)
    : m_quitOnClose(quitOnClose)
{
}

BOOL MainFrame::Open()
{
    if (!LoadFrame(IDR_MAINFRAME, WS_OVERLAPPEDWINDOW | FWS_ADDTOTITLE, nullptr, nullptr))
    {
        return FALSE;
    }
    ShowWindow(SW_SHOW);
    UpdateWindow();
    return TRUE;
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
            MessageBoxNotifier notifier;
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
