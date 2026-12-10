---
name: handoff
description: Write a short work-transfer note so a fresh agent can resume a WSA ticket. Use when asked to hand off, wrap up for the day, take a break, or pass work to the next agent or session.
disable-model-invocation: true
---

# Handoff

Write a short note that lets a fresh agent resume this task. Link to local artifacts. Do not copy them.

## When to use
- The user ends the day, takes a break, or continues in a new chat or session.

## Steps
1. Run `git -C "<worktree>" branch --show-current` and `git -C "<worktree>" status --short`.
2. Read `FEATURE_DIR/workflow-state.json` → `current_phase`, `status`, and the gates that are not pending.
3. List the local artifact paths for the task: spec.md, plan.md, tasks.md, acceptance-tests.md, test-profile.md, reviews/, `.scratchpad/`.
4. Write the note with the output format below. Keep it under 40 lines.
5. Save it as `FEATURE_DIR/handoff.md`. Overwrite the previous note. Without a feature dir, save it to `<repo>/specs/.handoff/<yyyy-mm-dd-hhmm>-<slug>.md`.
6. Reply with the saved path and the resume line.

## Output format
```markdown
# Handoff: <topic> (WSA-nn, #<issue>)

Goal: <one sentence>
Worktree/branch: <path> @ <branch>, <clean | N uncommitted files>
Pipeline: <current_phase> — <status>; gates passed: <list>

## Done
- <max 5 bullets>

## In progress
- <the exact thing mid-edit>

## Next
1. <concrete first action: file, command, or question>

## Artifacts
- <path> — <what it holds>

## Gotchas / open questions
- <only what a fresh agent would get wrong, re-ask, or is blocked on>
```

Resume line:

```text
Read <saved path> and continue from "Next". To continue the pipeline: /wsa-feature WSA-nn resume
```

## Done when
- The note is saved, under 40 lines, and its "Next" step names a file, a command or a question.

## Never
- Never paste artifact bodies, diffs, or the chat transcript into the note.
- Never commit or stage the note.
- Never include secrets, tokens, or connection strings.
