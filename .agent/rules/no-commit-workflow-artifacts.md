# No Commit for Workflow Artifacts

Never stage, commit, or include these paths in a PR unless the user explicitly names them:

- `specs/` — feature specs, plans, tasks, checklists, reviews, workflow state
- `.worktrees/` — feature worktrees
- `.claude/` — local links into `.agent/`
- `**/.scratchpad/`
- `**/graphify-out/` — the graphify code graph (rebuilt locally; see [graphify.md](graphify.md))

`.agent/` itself **is** committed: it is the shared workflow source.

## What a feature commits
- Product code, tests, build files, schema, and docs inside the ticket's owned paths.
- `docs/evidence/WSA-<nn>/` and `docs/traceability/WSA-<nn>.md` for that feature.

## Commit policy by workflow
- **wsa-feature:** commit per wave by default (opt-out: the user says not to). The workflow authorizes it; do not ask per commit. Never push unless asked.
- **Everything else:** commit only when the user asks.

```
# Good
git -C .worktrees/wsa-15-posting-dll add src/native/Workshop.Posting tests/native/Workshop.Native.Tests/Posting
# Bad
git add specs/ .claude/
```
