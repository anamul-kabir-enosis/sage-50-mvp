#pragma once

#include <cstddef>
#include <windows.h>

namespace wsa
{
namespace interop
{

constexpr long kSuccess = 0;
constexpr long kUnexpected = 9000;
constexpr long kViewOpenFailed = 4001;
constexpr std::size_t kMaxMessage = 1024;

inline const wchar_t* UnexpectedMessage()
{
    return L"An unexpected error occurred.";
}

}
}

struct WsResult
{
    unsigned structSize;
    long code;
    wchar_t message[1025];
};

struct WsStartInfo
{
    unsigned structSize;
    unsigned flags;
    wchar_t reservedCompany[64];
};

enum WsViewId
{
    WsView_Customers = 1,
    WsView_Vendors = 2,
    WsView_InvoiceList = 3,
    WsView_AccountingView = 4,
    WsView_Hello = 100
};

struct WsViewRequest
{
    unsigned structSize;
    int viewId;
    GUID sessionToken;
    GUID invoiceKey;
    int hasInvoiceKey;
};

enum WsTaskId
{
    WsTask_ShowMessage = 1,
    WsTask_DiagThrowNative = 900
};

struct WsTaskRequest
{
    unsigned structSize;
    int taskId;
    GUID sessionToken;
    GUID invoiceKey;
    int hasInvoiceKey;
    int silent;
};
