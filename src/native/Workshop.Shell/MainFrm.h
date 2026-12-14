#pragma once

#include "SessionCoordinator.h"

class MainFrame : public CFrameWnd
{
public:
    explicit MainFrame(bool quitOnClose);

    BOOL Open();

protected:
    afx_msg void OnDestroy();
    afx_msg void OnClose();
    void GetMessageString(UINT nID, CString& rMessage) const override;
    afx_msg void OnCompanyExit();
    afx_msg void OnStubCommand(UINT id);
    afx_msg void OnUpdateExit(CCmdUI* pCmdUI);
    afx_msg void OnUpdateCommand(CCmdUI* pCmdUI);
#ifdef _DEBUG
    afx_msg void OnDiagHello();
    afx_msg void OnDiagInjectError();
    afx_msg void OnDiagInjectNativeException();
    afx_msg void OnDiagSelfTest();
    afx_msg void OnDiagSessionCounters();
#endif

    DECLARE_MESSAGE_MAP()

private:
    wsa::shell::SessionCoordinator m_session;
    CStatusBar m_statusBar;
    bool m_quitOnClose;
};

// Creates the main frame and pumps messages until it closes (Company > Exit).
int ShellRunFrame();
