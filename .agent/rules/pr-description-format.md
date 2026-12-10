# PR Description Format

Analyze the diff against the base branch and the commit messages. Write reviewer-facing prose. Do not list commits or SHAs in the body.

## Title

```
WSA-<nn> - <short descriptive title>
```

## Body

```markdown
Closes #<issue>

### Summary
<1–3 sentences: what changed, why, and which requirement IDs it satisfies.>

---

### Changes
#### 1. <theme, e.g. "Posting transaction">
- <outcome-focused bullets>

### Architecture conformance
- Layers touched: <native MFC | posting DLL | native data | C++/CLI | COM | WinForms | Npgsql | schema | build>
- Forbidden substitutes introduced: none
- Owned paths only: <yes | contract-change #<n>>

### Test plan
- [ ] `build/build.ps1 -Configuration Debug` and `-Configuration Release`
- [ ] <scoped test commands with filters>
- [ ] <debugger checkpoint, when the ticket asks for one>

### Evidence
- `docs/evidence/WSA-<nn>/`
- `docs/traceability/WSA-<nn>.md`

---

### Notes
- <follow-ups, contract-change issues; omit when empty>
```

## Rules
- Group changes by theme, not by file.
- State clearly when a change has no runtime effect.
- The test plan has runnable commands, not intentions.
- End the body with the attribution line that the session's system instructions require.
