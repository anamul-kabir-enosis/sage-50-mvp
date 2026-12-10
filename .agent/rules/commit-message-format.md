# Commit Message Format

```
WSA-<nn> - <what changed in the code>
<optional body: why, scope boundary, constraints>
```

## Rules
- First line: `WSA-<nn> - <short message>`. `<nn>` is the ticket key from the GitHub issue title.
- **One change type per commit**: feature, test-only, refactor, build/config, schema, or docs. Split mixed waves into separate commits.
- The subject describes what shipped in the repository. A reader of `git log` alone must understand it.
- Do not use planning labels as the subject: `US1`, `T014`, `FR-003`, `Phase 2`, `Convergence`.
- Add the attribution trailer that the session's system instructions require.

| Bad | Good |
| --- | --- |
| `WSA-15 - US1` | `WSA-15 - Add idempotent save-operation lookup to posting DLL` |
| `WSA-11 - Phase 2 tests` | `WSA-11 - Add ADO money and date round-trip tests` |
| `WSA-09 - Convergence` | `WSA-09 - Release lease connection on failed managed open` |

## Example

```
WSA-09 - Release lease connection on failed managed open
Open unwinds native connection, lease and temp state in reverse order when the
Npgsql context fails schema_info verification.
```
