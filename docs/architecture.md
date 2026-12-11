# Architecture

Layering and technology choices are fixed by `.agent/constitution.md` (Principle I). This file records the contracts between layers.

## Boundary

The boundary between the native Win32/MFC shell and the managed WinForms views is the C++/CLI bridge (`Workshop.Bridge`). Native headers contain no managed types. Every struct starts with `unsigned structSize` (additive versioning only). Strings are UTF-16 `wchar_t`, null terminated. Contract owner: WSA-03 (ADR-0001 summarises the hosting model).

### Start info
- The launcher parses the command line and `WSA_FAULTS` into `StartInfo` (`Workshop.Contracts.Interop`) with the pure `StartInfoParser.Parse(args, isDebugBuild, faultsEnv, warnings)`.
- Fields: `ReservedCompanyCode` (from `--company`, null when absent, never acted on), `SelfTest` (Debug only, `--diagnostics-selftest`), `Faults`.
- An unknown argument, or `--company` without a value, produces a warning and is ignored.
- Native mirror: `WsStartInfo { structSize, flags (bit0 selfTest, bit1 shellStartFailure), reservedCompany[64] }`, passed to the shell as `WsShellRunArgs.startInfo` by `WsShell_Run`, which returns the process exit code.

### View ids and arguments
| View | Managed `ViewId` / native `WsViewId` |
| --- | --- |
| Customers | 1 |
| Vendors | 2 |
| InvoiceList | 3 |
| AccountingView | 4 |
| Hello (diagnostic) | 100 |

- Native opens a view with `WsBridge_OpenView(WsViewRequest{viewId, sessionToken, invoiceKey, hasInvoiceKey})`. The bridge calls `IViewFactory.Create(ViewId, ViewArguments, INativeTaskInvoker)`, then `IManagedView.Show/Activate`.
- There is one live instance per view id. A second open activates the existing one.
- `ViewArguments` carries `SessionToken` (`Guid.Empty` until the session ticket) and an optional `InvoiceKey` (drill-down).
- View numbers are frozen. Changes are additive only.

### Task request
- Managed asks native to do work with `INativeTaskInvoker.Run(TaskRequest{TaskId, SessionToken, InvoiceKey})`. Native receives `WsTaskRequest` through the `RunTask` callback registered with `WsBridge_RegisterNativeCallbacks`.
- Task ids: `ShowMessage` = 1; `DiagThrowNative` = 900 (Debug native only).
- The shell always runs `RunTask` under `GuardCall`. A native failure reaches managed code as `InteropException`.

### Error translation rules
| Rule | Statement |
| --- | --- |
| Code | int32. Any value is valid; unknown codes pass through unchanged. 0 is success and never raises. |
| Direction | Native to managed: non-zero code becomes `InteropException(code, message)`. Managed to native: `WsResult{code, message}`. |
| Message | UTF-16, preserved exactly up to 1024 characters (truncated beyond, with a log line). Null becomes the empty string. |
| Unexpected | Any non-`InteropException`, C++ or SEH exception becomes code 9000, "An unexpected error occurred."; the original text goes to the log only. |
| Reporting | The shell logs code and message and shows one native error box, `Error <code>: <message>`, caption `Workshop Accounting — Error`, owned by the main frame, then continues. A second error while a box is open is logged only. |
| Exit codes | 0 success; 1 unhandled launcher error; 10 shell start failure; 11 bridge or shell load failure; 12 self-test failure. The launcher returns the shell's code unchanged. |
| Fixture codes | 1001 injected native failure; 2002 Hello raise-error; 9000 unexpected; 4001 view open failed. |

No exception crosses the boundary: `ErrorGuard::GuardCall` wraps native functions reachable from managed code, every `WsBridge_*` export wraps its managed body in `try/catch`, and `GuardedHandler` plus `ThreadException` cover WinForms events.
