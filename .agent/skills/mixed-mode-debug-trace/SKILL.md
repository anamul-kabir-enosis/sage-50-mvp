---
name: mixed-mode-debug-trace
description: Trace a failure through the Workshop layers — MFC shell, C++/CLI bridge, managed WinForms and services, COM ADO/psqlODBC and Npgsql, down to PostgreSQL — using mixed-mode debugging, symbols, first-chance exceptions, ODBC and PostgreSQL logs. Use when a crash, hang, wrong value or exception crosses the native/managed boundary or the cause layer is unknown.
---

# Mixed-Mode Debug Trace

Find the layer where a failure starts, with evidence from each boundary it crosses.

## When to use
- A crash, hang, access violation, `SEHException`, wrong amount, or lost session with an unknown cause layer.
- A test fails only through the UI or only in Release.
- Companions: `run-desktop-app` to start the app, `test-run` to reproduce through a test, `create-github-bug` to log the result.

## Inputs
- The symptom and a reproduction: scenario id, test name, or manual steps. Ask when missing.
- The configuration (Debug or Release) and the commit SHA.

## Steps
1. Reproduce once and record the exact symptom: message, exit code, and the newest log in `%LOCALAPPDATA%\WorkshopAccounting\logs`.
2. Place the failure on the [Layer map](#layer-map). Start from the outermost layer that shows the symptom. Get the call chain to the next boundary with `graphify path "<entry symbol>" "<suspect symbol>" --graph <graph>` (`.agent/rules/graphify.md`), then confirm each C++/CLI hop by reading it: the graph can miss them.
3. Set up symbols: PDBs from `out/<Configuration>/` (both configurations build PDBs). Add the Microsoft symbol server for system DLLs.
4. Attach Visual Studio with **Mixed (.NET Framework and Native)**. Enable first-chance breaks for C++ exceptions, Win32 exceptions, and `System.Runtime.InteropServices.SEHException`, `COMException` and `NpgsqlException`.
5. Break at the boundary that the layer map names. Inspect the inputs and outputs there.
6. Turn on the data-layer traces from [Traces](#traces) only for the layer under suspicion.
7. Move one layer inward at a time until the first wrong value or the first error appears.
8. Write the finding: the layer, the file and line, the evidence, and the smallest reproduction. When a fault point reproduces it, name the fault point.
9. Turn the traces off again.

## Layer map
| Layer | Boundary to break on | Typical failures |
| --- | --- | --- |
| Launcher (.NET 4.8, STA) | `Main`, unhandled-exception handler | MTA thread, missing DLL, bad config path |
| Bridge (C++/CLI) | `WsBridge_*` exports, `ShellHost.Run`, marshaling helpers | Exception crossing unmanaged frames, string/decimal marshaling, `gcroot` lifetime |
| MFC shell / Tasks | `OnCmdMsg` handlers, `DoDataExchange`, `OnOK` | `AFX_MANAGE_STATE` missing, wrong resource ID, modal loop re-entry |
| Posting DLL | Exported posting API entry and exit | Partial write, rounding, negative stock |
| COM ADO / psqlODBC | `_ConnectionPtr::Open`, `Execute`, `BeginTrans`/`CommitTrans` | Failed `HRESULT`, ODBC type mapping, 32-bit vs 64-bit DSN |
| Managed data (Npgsql) | Repository methods, transaction scope | Wrong connection (catalog vs company), timeouts |
| COM service | Class factory `CreateInstance`, registration | Not registered for x86, apartment mismatch |
| PostgreSQL 18 | Server log | Constraint violations, deadlocks, lock waits |

## Traces
- **psqlODBC**: in the 32-bit ODBC administrator (`%WINDIR%\SysWOW64\odbcad32.exe`), set `Debug=1` and `CommLog=1` on the DSN, or add `Debug=1;CommLog=1` to the connection string. Logs go to the driver's log folder.
- **Npgsql**: set `NpgsqlLoggingConfiguration` to the app logger at Debug level for one run.
- **PostgreSQL**: `psql -d postgres -c "show log_directory"`. Temporarily set `log_min_duration_statement = 0` with `ALTER DATABASE <wsa db> SET ...` on the feature database only.
- **Loader**: run `dumpbin /dependents` on a module that fails to load. Check `corflags` for `32BITREQ`.
- **Hangs**: capture a dump (`procdump -ma <pid>`) and inspect the UI thread stack for a message-loop or lock wait.

## Output format
```text
Symptom: <what the user sees>
Origin: <layer> — <file>:<line>
Evidence: <log line, value, HRESULT, stack frame>
Path: <outer layer> → … → <origin>
Repro: <test name | scenario id | steps> [fault point: <name>]
Next: fix in <owned path> | contract-change for <ticket> | bug issue
```

## Done when
- The origin layer and line are named with evidence, or the remaining unknown layer is named with the next trace to run.

## Never
- Never leave ODBC, Npgsql or PostgreSQL debug logging on after the trace.
- Never set logging options on a database without the `wsa_` prefix.
- Never fix code outside the ticket's owned paths while tracing.
