# sdd-issues-sync

Mirror a feature's task progress to its GitHub ticket issue: one progress comment by default, or sub-issues for tasks marked for split.

Not a pipeline step. Outward-facing: run only when the user asks in chat, and confirm the target issue before posting.

## Inputs
- `FEATURE_DIR`, `TICKET_KEY`, `ISSUE` from `Get-FeaturePrerequisites.ps1 -RequireTasks`.
- `FEATURE_DIR/tasks.md`.
- `.agent/workflow/config.json` → `github_repo`.
- `$ARGUMENTS`: `comment` (default) or `split` (create sub-issues for tasks tagged `[split]`).

## Outputs
- `comment`: one comment on the ticket issue, created once and then edited in place.
- `split`: one sub-issue per `[split]` task without an existing issue, linked to the ticket issue.

## Steps
1. Run `pwsh -File .agent/workflow/scripts/Get-FeaturePrerequisites.ps1 -RequireTasks`.
2. Read `github_repo` from config.json. Check that `git -C <WORKTREE> remote get-url origin` points to the same repository. Mismatch → stop.
3. Check `gh auth status`. Not authenticated → stop and tell the user to sign in with `gh auth login`. Never ask for or handle a token.
4. Parse tasks.md: id `T###`, checkbox state, story label, phase, description (strip `- [ ]`, `[P]`, `[USn]`, `[test-impact:…]`).
5. Show the user what will be posted: the issue number and title, and either the comment body or the list of sub-issue titles. Wait for "yes".

### Mode `comment`
6. Build the body:
   ```markdown
   <!-- wsa-progress:<TICKET_KEY> -->
   ### Progress (<done>/<total> tasks)
   - [x] T001 Setup: …
   - [ ] T010 US1: …
   _Synced from specs/<branch>/tasks.md at <UTC time>._
   ```
7. Find an existing comment with the marker: `gh api repos/<repo>/issues/<ISSUE>/comments --paginate`, match `wsa-progress:<TICKET_KEY>`.
8. Found → `gh api -X PATCH repos/<repo>/issues/comments/<id> -f body=@<file>`. Not found → `gh issue comment <ISSUE> --repo <repo> --body-file <file>`.

### Mode `split`
6. List existing issues in both states: `gh issue list --repo <repo> --state all --search "<TICKET_KEY> T" --json number,title --limit 200`.
7. Dedupe by task id: a title matching `\b<TICKET_KEY> T\d{3}\b` means the task already has an issue. Report "T012 already has #45, skipping".
8. Create each missing one: title `<TICKET_KEY> T012: <description>`, body with the task line, the parent link `Part of #<ISSUE>`, and the scenario ids.
9. Link it as a sub-issue: `gh api -X POST repos/<repo>/issues/<ISSUE>/sub_issues -F sub_issue_id=<id>`. A failure here is reported, not retried.

## Output format
```text
Issue: #<ISSUE> <title>
Mode: comment (created | updated) | split (created <n>, skipped <n>)
Links: <comment url | issue urls>
```

## Never
- Never post without the user's "yes" in this session.
- Never create issues in a repository other than `github_repo`.
- Never close, relabel, or edit the ticket issue body.
- Never print or store an access token.
