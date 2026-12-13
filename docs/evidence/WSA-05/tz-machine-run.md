# WSA-05 machine time-zone run (T079; US2-AC5, plan D8(c))

**Status: not run. Deferred by the operator on 2026-12-13, owner: operator.**

`WSA_ALLOW_TZ_CHANGE` is not opted in, so the machine time zone was not changed. No result exists for a machine at UTC-12 or UTC+14. No script reads that variable; the opt-in run is a manual procedure.

## Substitute: PostgreSQL session `TimeZone` proof

These tests passed in the final verify of 2026-12-13 (`final-verify.log`), each with session zones `Etc/GMT+12` (UTC-12) and `Etc/GMT-14` (UTC+14):

| Path | Test | What it asserts |
| --- | --- | --- |
| Managed | `DateFormatTests.Proof_TimeZoneUtcMinus12AndPlus14_NpgsqlDateUnchanged` | date 2026-01-01, `MATCH`, and `show timezone` returns the zone under test |
| Native | `NativeProofExportTests.ReadProofRowCanonical_TimeZoneUtcMinus12AndPlus14_DateUnchanged` | canonical line with date 2026-01-01; it does not read the session zone back |

## What the substitute does not prove

A session `TimeZone` does not change the Windows time zone, so it cannot show that the client code is free of a local-time conversion on a machine in another zone. The formatter unit tests (`ProofRowFormatTests`, native `DateFormatTests`) use boundary dates on the machine's own zone. The "machine time zone" wording of US2-AC5 stays unproved.

## Procedure for the operator

1. Record the current zone with `tzutil /g`.
2. With `WSA_ALLOW_TZ_CHANGE=1`, in a `try` block: `tzutil /s "Dateline Standard Time"` (UTC-12), run `db/proof/Invoke-SelfTest.ps1` and `NativeProofExportTests`; then the same with `tzutil /s "Line Islands Standard Time"` (UTC+14).
3. In the `finally` block restore the recorded zone with `tzutil /s`.
4. Replace this status with both zones, both outputs and the restore.
