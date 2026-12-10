<!-- PR title: WSA-[nn] - [short descriptive title]   (rules/pr-description-format.md) -->
Closes #[issue]

### Summary
[1–3 sentences: what changed, why, and which requirement ids it satisfies.]

---

### Changes
#### 1. [Theme, e.g. "Posting transaction"]
- [Outcome-focused bullet]

#### 2. [Theme]
- […]

### Architecture conformance
- Layers touched: [native MFC | posting DLL | native data | C++/CLI | COM | WinForms | Npgsql | schema | build]
- Forbidden substitutes introduced: none
- Owned paths only: [yes | contract-change #[n]]

### Test plan
- [ ] `pwsh -File build/build.ps1 -Configuration Debug` and `-Configuration Release`
- [ ] [Scoped test command with filter, from test-profile.md]
- [ ] [Debugger checkpoint, when the ticket asks for one]

### Evidence
- `docs/evidence/WSA-[nn]/`
- `docs/traceability/WSA-[nn].md`

---

### Notes
- [Follow-ups, contract-change issues; delete this section when empty]

🤖 Generated with [Claude Code](https://claude.com/claude-code)
