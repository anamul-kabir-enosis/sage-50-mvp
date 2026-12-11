#pragma once

class ShellApp : public CWinApp
{
public:
    BOOL InitInstance() override;
};

extern ShellApp theApp;
