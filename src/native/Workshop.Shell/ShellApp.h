#pragma once

class ShellApp : public CWinApp
{
public:
    BOOL InitInstance() override;
    BOOL PreTranslateMessage(MSG* pMsg) override;
};

extern ShellApp theApp;
