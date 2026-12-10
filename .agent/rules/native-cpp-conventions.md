# Native C++ Conventions

Applies to `src/native/**` and `tests/native/**`.

## Toolchain
- MSVC toolset **v142**, platform **Win32**, `/std:c++17`, `/W4`, `/permissive-`.
- Do not use v143-only library or language features.
- Generate PDBs in Debug and Release (`/Zi`, `/DEBUG:FULL`).

## Errors
- Return `Result`/`Result<T>` from `Workshop.Common` at module boundaries. Never let a C++ exception cross a DLL export or the C++/CLI boundary.
- Map `HRESULT` and `_com_error` to `Result` codes at the adapter edge. Keep the original code and message.
- Every error code has one meaning. Add codes only in `Workshop.Common/ErrorCodes.h`.

## Resources
- Use RAII for every handle: `CComPtr`, `_ConnectionPtr`, `std::unique_ptr` with a custom deleter, `TransactionScope`.
- No naked `new`/`delete` outside MFC object patterns that MFC itself deletes (`PostNcDestroy` for modeless dialogs).

## Data types
- Money is `wsa::Money` (fixed-point). Never use `float` or `double` for money, quantities, or rates.
- Dates are `wsa::Date` (y/m/d). Convert from and to `VT_DATE` only inside the data adapter.
- Strings are `std::wstring`/`CString` (UTF-16). Convert to UTF-8 only at a documented boundary.

## Exports
- Export with a module macro (`WSA_POSTING_API`). Exported signatures use only types from `Workshop.Common` or plain C types.
- Exported C entry points (`WsShell_Run`, `WsBridge_*`) take a struct pointer and return a `Result` code.

## Threading
- The UI thread is the STA thread that the launcher created. Do not create other UI threads.
- Long operations show progress on the UI thread with a message pump, or run on a worker that posts a message back. Never touch MFC windows from a worker thread.

## Test hooks
- Call fault points only through `WSA_FAULT_POINT("name")` from `Workshop.Common/testhooks`. The macro compiles to nothing unless `WSA_TEST_HOOKS` is defined.
