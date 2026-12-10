# C++/CLI Bridge Conventions

Applies to `src/bridge/Workshop.Bridge/**`.

## Role
- The bridge is the only native↔managed boundary. It marshals typed requests, stable keys, session tokens, and errors.
- Keep business logic out of the bridge. It converts, validates the token, calls, and translates the result.

## Files
- One file per feature: `BridgeHost`, `BridgeSession`, `BridgeMasters`, `BridgeProvisioning`, `BridgeInvoiceList`, `BridgeAccountingView`, `NativeCallbacks`, `ManagedViews`, `NativeTaskRegistry`.
- Native headers in `Workshop.Common/interop/` contain no managed types. Managed DTOs live in `Workshop.Contracts`.

## Marshalling
- Strings: `msclr::interop::marshal_as<std::wstring>` and `marshal_as<System::String^>`.
- Keys and tokens: GUIDs cross as `GUID` ↔ `System::Guid`. Never pass a database name or SQL text across the boundary.
- Money crosses as a scaled integer (cents) or `System::Decimal`. Never as `double`.
- Hold managed objects in native classes only with `gcroot<>`/`msclr::auto_gcroot<>`. Pin with `pin_ptr` only for the duration of one call.

## Errors and exceptions
- Catch every managed exception in each native-callable entry point. Return a `Result` code with the message.
- Convert every native `Result` failure into `WorkshopInteropException` (code + message) on the managed side.
- No exception crosses the boundary unhandled.

## Session token
- Every entry point that touches company data validates the `SessionToken` first and returns `StaleSession` when it does not match.

## WinForms hosting
- Show forms modeless, owned by the MFC frame (`IWin32Window` wrapper over the frame `HWND`), on the UI thread.
- Track open forms per view id and per session token. Close them on `SessionClosing`.
