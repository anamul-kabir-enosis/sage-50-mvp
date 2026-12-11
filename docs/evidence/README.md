# Evidence

Each ticket saves the output that proves its work here, so a reviewer can check the result without the author.

## Layout

- One folder per ticket: `docs/evidence/WSA-nn/`, for example `docs/evidence/WSA-07/`.
- The ticket's own evidence tasks write their files at the top of that folder: test result files, command output, logs and debugger checkpoints.
- The workflow engine's final verify copies its test result files (TRX, XML, logs) to `docs/evidence/WSA-nn/verify/`.
- `docs/traceability/WSA-nn.md` links every file here to the scenario it proves.

## Committing evidence

- Evidence is committed with the ticket. The last rule of `.gitignore`, `!docs/evidence/**`, keeps every file here committable, even when its name matches a build-output pattern such as `*.log` or `[Dd]ebug/`.
- A ticket writes only inside its own `docs/evidence/WSA-nn/` folder.

## Sanitizing

Evidence is sanitized before it is committed. It holds no user name, machine name or local path:

- The worktree root becomes `{repo}` and the user profile folder becomes `{home}`, in both `\` and `/` forms.
- Test result XML is edited as XML, not as text, so it still loads; machine and user attributes are removed and the result timestamps are kept.
- No repository slug, URL or token is written to an evidence file.
