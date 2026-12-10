# Traceability

Each ticket writes one traceability file that links its requirements and scenarios to the tests and the evidence that prove them. A reviewer can then check every scenario without asking the author.

## File

- One file per ticket: `docs/traceability/WSA-nn.md`, for example `docs/traceability/WSA-07.md`.
- Start from the workflow engine's template, `.agent/workflow/templates/traceability-template.md`. Keep its columns exactly, because a later ticket aggregates every file into one matrix.
- The header line names the issue, the branch and the candidate commit.

## Columns

One row per requirement and scenario:

| Requirement | Scenario | Test | Evidence |
| --- | --- | --- | --- |

- **Requirement**: the MVP spec id the row traces (`CO-0x`, `MD-0x`, `IN-0x`, `AC-0x`, `T0x`). A ticket whose issue cites none of these ids writes the FR id of its own spec instead, followed by `#<issue> AC<k>` where the row proves acceptance criterion `k` of the issue, for example `FR-005; #2 AC1`.
- **Scenario**: the scenario id from the ticket spec, `US<n>-AC<m>`, or a supporting test id.
- **Test**: test project / class / method, or the command or check that produced the evidence.
- **Evidence**: the file under `docs/evidence/WSA-nn/` that holds the result.

## Manual checks

Every scenario that no test proves gets a row in a second table under the heading `## Not automated`, with the reviewer and the date of the manual check:

## Not automated

| Requirement | Scenario | Manual evidence |
| --- | --- | --- |
