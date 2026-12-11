# WSA-02 package provenance

Rows recorded here until the T001 issue merges them into `docs/provenance.md` (the file is outside this ticket's owned paths; T001 is waived by the operator, so no issue was opened). Versions are pinned once in `build/versions.props` and locked in each project's `packages.lock.json`.

| Package | Version | Origin | License | Used by | Ticket |
| --- | --- | --- | --- | --- | --- |
| `NUnit` | 3.14.0 | third-party package (nuget.org) | MIT | `tests/managed/Workshop.Core.Tests`, `Workshop.Data.Tests`, `Workshop.Acceptance` | WSA-02 |
| `NUnit3TestAdapter` | 4.5.0 | third-party package (nuget.org) | MIT | the same three test projects (vstest discovery) | WSA-02 |
| `Microsoft.NET.Test.Sdk` | 17.11.1 | third-party package (nuget.org) | MIT | the same three test projects | WSA-02 |
| `FlaUI.UIA3` | 4.0.0 | third-party package (nuget.org) | MIT | `tests/managed/Workshop.Acceptance` (UI Automation client) | WSA-02 |

None of these packages comes from a commercial accounting product. Npgsql is not referenced by this ticket.
