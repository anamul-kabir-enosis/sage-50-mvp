# MFC Conventions

Applies to `src/native/Workshop.Shell/**` and `src/native/Workshop.Tasks/**`.

## Module state
- Start every exported function of an MFC DLL with `AFX_MANAGE_STATE(AfxGetStaticModuleState());`.
- Load resources only from the module that owns them.

## Resources and IDs
- Put dialogs and strings in the feature's `.rc2` file (`company.rc2`, `item.rc2`, `invoice.rc2`). Never add a feature dialog to the root `.rc` file.
- Use only the ID range of the feature header: `ids_shell.h` 100–1999, `ids_company.h` 2000–2999, `ids_session.h` 3000–3499, `ids_item.h` 5000–5999, `ids_invoice.h` 6000–6999.
- `.rc`, `.rc2`, `.vcxproj`, and `.sln` files keep CRLF line endings.

## Commands
- Route menu commands through message maps in the per-area command file (`CmdCompany.cpp`, `CmdMaintain.cpp`, `CmdTasks.cpp`, `CmdLists.cpp`, `CmdSession.cpp`).
- Every company command has an `ON_UPDATE_COMMAND_UI` handler that enables it only when `SessionCoordinator` reports **Ready**.

## Dialogs
- Task windows (item, invoice) are modeless. Delete them in `PostNcDestroy`.
- Keep an **edit buffer** that is separate from the persisted record. Validate the buffer, then build the record.
- On a validation error: focus the control, show the message, and keep all entered values.
- Register each editor as an `IUnsavedWorkParticipant` for its session token, and unregister it in `OnDestroy`.
- Controls keep their resource IDs as UI Automation IDs. Do not change an ID after a FlaUI test uses it.

## Data access
- Dialogs never use ADO directly. Call the `Workshop.NativeData` repositories or the posting DLL.
