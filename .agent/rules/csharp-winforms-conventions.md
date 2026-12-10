# C# and WinForms Conventions

Applies to `src/managed/**` and `tests/managed/**`.

## Platform
- Target `net48`, platform `x86`, C# language version 7.3. Use no API that .NET Framework 4.8 lacks.
- `TreatWarningsAsErrors` is on. Fix warnings; do not suppress them without a comment that gives the reason.

## Layering
- Form → Controller → Business model → Repository. Forms hold no SQL and no business rules.
- Controllers in `Workshop.Core` are UI-agnostic and unit-testable.
- Repositories in `Workshop.Data` take an `ICompanyContext` and check that the session token is still valid.

## WinForms
- Name every input control `<form>_<field>` (for example `customer_code`). FlaUI tests find controls by this name.
- Validation errors use an `ErrorProvider` on the field. The form keeps the entered values.
- Dirty tracking adds `*` to the title. Close with unsaved changes asks *Save / Discard / Cancel*.
- Open forms register as unsaved-work participants for their session token. On `SessionClosing`, close forms that have no pending changes.
- Do not block the UI thread for longer than 200 ms. Long queries run async and marshal results back with `BeginInvoke`.

## Interop
- Never call native code except through `Workshop.Bridge`.
- The COM service in `Workshop.ComServices` is the only `[ComVisible(true)]` type.

## Comments
- Add `<summary>` XML docs to public members you create or change. Do not add docs to untouched members.
