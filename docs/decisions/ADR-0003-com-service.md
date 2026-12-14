# ADR-0003: COM session-status service: in-process class object for the application lifetime

## Status

Accepted (activation evidence: `docs/evidence/WSA-04/activation-proof.txt`)

## Context

Constitution Principle I requires a COM-visible session-status service with an application-lifetime class factory, called from a native command. WSA-04 (FR-007 to FR-009, FR-012, FR-015) must choose how the class object is registered, how long it lives, what is released when it is revoked, and when the status command is available.

## Decision

The launcher registers the managed class object for its own process only, keeps it registered while the native shell runs, and revokes it when the shell returns. Native code activates it with `CoCreateInstance`; nothing is written to the registry.

### Activation flags

| Side | Choice | Reason |
| --- | --- | --- |
| Registration | `RegistrationServices.RegisterTypeForComClients` | Registration-free: no administrator rights, no registry writes, no P/Invoke from managed code |
| `CLSCTX` | `RegistrationClassContext.InProcessServer`; the caller passes `CLSCTX_INPROC_SERVER` | The class object is visible to this process only, so a second application instance never uses the server of the first |
| `REGCLS` | `RegistrationConnectionType.MultipleUse` | One registration serves every activation of the run |

Task T020 proved native activation with these flags (`hr=0x00000000`), so the planned fallback to `LocalServer` was not used. The registering thread and the calling thread are the same launcher STA; no proxy/stub and no type library are registered.

Rejected alternatives: an own `IClassFactory` with `CoRegisterClassObject` (P/Invoke from managed code and more code); a `LocalServer` context (offers the class to other processes); registry registration with `regasm` (needs registry writes).

### Lifetime

- `ComHost.Run` registers through `SessionStatusBridge.Start` before the shell runs, and revokes through `SessionStatusBridge.Stop` in a `finally` block around the shell run. A shell that fails to start, or a managed exception that leaves the shell run, therefore still revokes.
- A registration failure is logged with its HRESULT and startup continues. The status command then reports the service as not available. `--no-com-register` (Debug only) gives the same state on purpose.

### What revocation releases

`SessionStatusHost.Stop` unregisters the class object, counts the instances that callers still hold, writes the `com exit` line and then drops the references of the host: the registration cookie, the revoke delegate, the list of created instances (with the counters) and the session source. The log reference is kept. It never releases a reference that a caller holds.

Process exit reclaims any instance a caller still holds, with its callable wrapper.

| Result at `Stop` | Exit log line | Exit code |
| --- | --- | --- |
| Revoked, no instance held | `com exit instances=0 revoked=true` | the shell's |
| Revoked, instances still held | `com exit instances=<n> revoked=true` (WARN) | the shell's; 12 in a `--diagnostics-selftest --com` run |
| Revocation threw | `com exit instances=<n> revoked=false hr=0x........` (ERROR) | the shell's; 12 in a `--diagnostics-selftest --com` run |
| Service was not registered | `com exit instances=0 the service was not registered` | the shell's |

A failed self-test check also gives 12, when the shell's code is 0. A managed exception that leaves the shell run ends with the launcher's unhandled-error code 1.

### Exception: the process ends without the shell returning

FR-008 applies after the native shell returns. When the process ends before that, `Stop` does not run, no `com exit` line is written, and Windows removes the in-process class object with the process; process exit also reclaims everything the host holds. This covers the `::ExitProcess(12)` of the WSA-03 Hello self-test (failure or watchdog, `Diagnostics.cpp`), a crash and a forced termination.

### The status command is always enabled

**Company > Session status** is enabled in every session state, including with no session. It only reads and reports. Its update handler is mapped before the range that disables the other company commands.

## Consequences

- WSA-09 must keep **Company > Session status** enabled when it adds session gating.
- WSA-09 supplies real answers through the shipped source, `SessionStatusProvider.cs`. The host creates it on first use and drops it at `Stop`. `IWorkshopSessionStatus`, `ISessionStatusProvider` and `SessionState` are frozen and do not change for this.
- Calls run on the launcher STA. A caller on another thread or apartment is not supported or tested, and the instance list of the counters is not synchronised.
- `Workshop.Common/com/SessionStatusSelfTest.h` (`CheckShippedSource`) requires the shipped source to answer No company, an empty company and token, and `E_NOTIMPL` for the company list. When WSA-09 gives that source a company list (even an empty one), `--diagnostics-selftest --com` exits 12 and these `SessionStatusTests` fail: `ComSelfTest_ShippedSource_CompanyListIsNotImplemented`, `ComSelfTest_DebugBuild_CallsFourOperationsAndExitsZero`, `ComSelfTest_ProbeSource_ValuesCrossTheComBoundary` and `ComSelfTest_AfterRevocation_ActivationReportsClassNotRegistered`. WSA-04 owns these files, so WSA-09 changes them through a `contract-change` issue.
- The host holds each created instance until the next activation or count (the Debug counter dump, or `Stop`) finds that its callers released it, so the list does not grow with the number of status checks.
- A later COM class in this process needs its own registration and revocation; this one does not cover it.

## Ticket

WSA-04 (issue #5).
