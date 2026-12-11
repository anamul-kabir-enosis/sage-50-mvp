#pragma once

#include "SessionCoordinator.h"

class MainFrame : public CFrameWnd
{
public:
    explicit MainFrame(bool quitOnClose);

    BOOL Open();

protected:
    afx_msg void OnDestroy();
    afx_msg void OnCompanyExit();
    afx_msg void OnStubCommand(UINT id);
    afx_msg void OnUpdateExit(CCmdUI* pCmdUI);
    afx_msg void OnUpdateCommand(CCmdUI* pCmdUI);

    DECLARE_MESSAGE_MAP()

private:
    wsa::shell::SessionCoordinator m_session;
    bool m_quitOnClose;
};

// Creates the main frame and pumps messages until it closes (Company > Exit).
int ShellRunFrame();
