<!-- PR title: WSA-<nn> - <short descriptive title>. Format: .agent/rules/pr-description-format.md. Replace every placeholder; tick each box only when it is true. -->
Closes #<issue>

### Summary
<!-- 1–3 sentences: what changed, why, and which requirement ids it satisfies. -->

---

### Changes
#### 1. <!-- Theme, for example "Posting transaction" -->
- <!-- Outcome-focused bullet. Group by theme, not by file. State it when a change has no runtime effect. -->

### Architecture conformance
- Layers touched: <!-- native MFC | posting DLL | native data | C++/CLI | COM | WinForms | Npgsql | schema | build -->
- Forbidden substitutes introduced: none
- Owned paths only: <!-- yes | contract-change #<n> -->
- [ ] `pwsh -File .agent/workflow/scripts/Test-OwnedPaths.ps1 -FeatureDir <FEATURE_DIR>` reports zero violations, and the diff against the base branch touches only the ticket's owned paths.

### Test plan
- [ ] `pwsh -File build/build.ps1 -Configuration Debug` and `-Configuration Release`
- [ ] <!-- Scoped test command with its filter -->
- [ ] <!-- Debugger checkpoint, when the ticket asks for one -->

### Evidence
- [ ] `docs/evidence/WSA-<nn>/` holds the test output, logs and debugger checkpoints.
- [ ] `docs/traceability/WSA-<nn>.md` has one row per scenario or requirement, with its test and evidence file.

### Definition of Done
- [ ] The build is clean (warnings-as-errors where configured).
- [ ] The ticket's tests pass.
- [ ] There are no edits outside owned paths.
- [ ] Traceability and evidence are present.
- [ ] The provenance statement is in the PR.
- [ ] The debugger checkpoints are documented where the ticket asks for them.

### Provenance
- [ ] Provenance statement: everything in this PR was written for this repository; no text, artwork, names, account numbers or code come from any commercial accounting product or its training material; fixtures use only the spec's fictional data; every third-party package is recorded in `docs/provenance.md`.

---

### Notes
- <!-- Follow-ups and contract-change issues; delete this section when empty. -->
