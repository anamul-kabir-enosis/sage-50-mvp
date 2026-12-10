---
name: quality-review
description: Run a pre-commit self-review of a Workshop change — scenario coverage, layer conventions, owned paths, tests, Debug and Release builds. Use before feature-handoff, before the merge_ready gate, or when the user asks for a quality pass before a commit or PR.
disable-model-invocation: true
---

# Quality Review

Check a change against the constitution, layer rules and the ticket before it is committed or handed off.

## When to use
- After implementation tests pass, and before a commit, a handoff, or a PR draft.
- Next: `handoff` (the `feature-handoff` command) or `pr-review` (the `review-pr` command).

## Inputs
- Worktree root and FEATURE_DIR from `context-pack.md`. Without a feature, use the repo root and the current branch.

## Steps
1. List changed files: `git diff --name-only origin/<base_branch>...HEAD` plus `git status --short`.
2. Run `pwsh -File .agent/workflow/scripts/Test-OwnedPaths.ps1 -FeatureDir <FEATURE_DIR>`.
3. For each changed layer, open its rule in `.agent/rules/` and check the diff against it.
4. Check each P1 scenario id in acceptance-tests.md: it needs a test, and the test must pass.
5. Build Debug and Release with the `build-msbuild` skill.
6. Run the scoped tests for the highest test-impact with the `test-run` skill.
7. Check the maintainability list below. Write down any intentional compromise: the principle, the reason, the impact, and the future refactor.
8. Report pass or blockers.

## Checklist
- [ ] P1 scenarios are implemented and each has a passing test.
- [ ] Constitution conformance table: no forbidden substitute in the diff.
- [ ] Money is `decimal`/`Money`, never `double`/`float`. Dates follow the spec.
- [ ] Every DB write path has an explicit transaction and rollback on error.
- [ ] HRESULTs are checked, and exceptions are translated at the bridge.
- [ ] No resource ID outside the ticket's `res/ids_*.h` range.
- [ ] No secrets, connection strings, debug output, or commented-out code.
- [ ] Error messages name the record and the fix.
- [ ] Owned-path check passes. Evidence and traceability files are updated.
- [ ] Debug and Release builds pass.
- [ ] Maintainability: single responsibility, no duplication across layers, no speculative abstraction (Principle IX).

## Output format
```text
Quality review: pass | blockers
Blockers:
- <file>:<line> — <issue> — <rule or principle>
Compromises:
- <principle> — <reason> — <impact> — <future refactor>
Next: feature-handoff | review-pr
```

## Done when
- Every checklist item is marked, and each blocker cites a file and a rule.

## Never
- Never paste full diffs into the report. Reference paths and lines only.
- Never fix blockers during the review. Report them first.
