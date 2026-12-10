# COM and ADO Conventions

Applies to `src/native/**/com/**`, `src/managed/Workshop.ComServices/**`, `src/native/Workshop.NativeData/**`, and every COM call site.

## COM
- Generate every GUID (CLSID, IID) fresh for this repository. Record it in `docs/provenance.md`.
- The IDL in `Workshop.Common/com/` is the contract. After merge, change an interface only by adding a new interface.
- The managed implementation matches the IDL vtable order, with `[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]` and `[ClassInterface(ClassInterfaceType.None)]`.
- Native callers use `CComPtr`/`CComBSTR`/`CComSafeArray`. Check every `HRESULT` with `FAILED(hr)` and report the code.
- The launcher registers the class object after STA initialization and revokes it after the shell returns. Nothing else registers or revokes it.

## ADO over ODBC
- Use `#import` ADO smart pointers (`_ConnectionPtr`, `_CommandPtr`, `_RecordsetPtr`) only inside `Workshop.NativeData`.
- Connect to the 32-bit psqlODBC driver with a DSN-less connection string built by `AdoConnectionFactory`. Never build connection strings elsewhere.
- Pass every value as an ADO parameter (`CreateParameter`). Never concatenate values into SQL text.
- Money: `adNumeric` with precision 12 and scale 2 through `VT_DECIMAL`. Dates: `adDBDate`.
- Catch `_com_error` at the adapter edge. Map the SQLSTATE from the ODBC error: `23505` unique, `23503` foreign key, `40001`/`40P01` serialization or deadlock, connection loss `DbUnavailable`.
- Transactions: `RecordSession::Begin`/`Commit`/`Rollback` only, through RAII `TransactionScope`.
- Lock rows that a transaction will update with `SELECT … FOR UPDATE` in ascending key order.
- Set `application_name=wsa-<session token>` on every company connection.
