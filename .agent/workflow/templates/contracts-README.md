# Contracts: [FEATURE NAME]

<!-- Copy to FEATURE_DIR/contracts/README.md. Write one file per contract. Skip contracts/ when the ticket has no interface that another ticket or layer consumes. -->

A contract is any interface that crosses a layer or a ticket boundary. Contracts are designs, not implementation. Each file states: owner ticket, consumers (WSA keys), the interface, error behaviour and versioning.

| Kind | File name | Content |
| --- | --- | --- |
| COM interface | `com-[name].idl.md` | IDL (interface, GUID placeholder, methods, HRESULTs), class factory lifetime, registration |
| Bridge API | `bridge-[name].h.md` | Native-facing C++ declarations exported by `Workshop.Bridge`, marshaling of strings, decimals and dates, exception translation |
| Managed interface | `managed-[name].cs.md` | C# interface/DTO signatures in `Workshop.Contracts`, threading (STA) expectations |
| Native API | `native-[name].h.md` | Exported functions or classes of the posting DLL or common library, transaction semantics |
| SQL schema | `sql-[name].md` | Tables, columns and constraints that other tickets read; migration id; catalog vs company DB |
| Resource IDs | `resource-ids.md` | IDs used from the ticket's pre-allocated `res/ids_*.h` range: command, dialog, control |
| Test hooks | `fault-points.md` | Named fault points (`WSA_FAULTS=point:action`) this ticket adds or uses |

## Rules

- Never change a contract owned by another ticket. Open a `contract-change` issue instead (rules/file-ownership.md).
- A breaking change to a contract this ticket owns lists every consumer and its migration.
- Keep identifiers (interface names, table names, IDs) identical to the code that implements them.
