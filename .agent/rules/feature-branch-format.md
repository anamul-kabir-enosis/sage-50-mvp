# Feature Branch Format

Every feature works from one GitHub issue that carries a ticket key `WSA-<nn>` in its title, for example `[WSA-09] Company session lifecycle …`.

## Pattern

```
wsa-<nn>-<short-name>
```

- `<nn>`: the two-digit ticket key number from the issue title (not the GitHub issue number).
- `<short-name>`: a kebab-case slug of 2–4 words.

| Issue | Branch, worktree, and `FEATURE_DIR` name |
| --- | --- |
| #10 `[WSA-09] Company session lifecycle …` | `wsa-09-session-lifecycle` |
| #16 `[WSA-15] Native posting DLL …` | `wsa-15-posting-dll` |

## Rules
- `specs/<name>/` (FEATURE_DIR), `.worktrees/<name>/`, and the branch use the same name.
- The `spec.md` header field **Feature Branch** equals the branch name.
- Resolve the ticket with `gh issue view <number> --json number,title,body,labels`. Use the key from the title, not the issue number.
- Create the branch and worktree only with `.agent/workflow/scripts/New-FeatureWorktree.ps1` (called by `Invoke-Intake.ps1`).
- Base branch: the repository's integration branch recorded in `.agent/workflow/config.json` → `base_branch`.
- Commits use `WSA-<nn> - <message>` ([commit-message-format.md](commit-message-format.md)).
- PRs use the title `WSA-<nn> - <title>` and include `Closes #<issue>` ([pr-description-format.md](pr-description-format.md)).
