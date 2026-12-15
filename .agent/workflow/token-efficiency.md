# Token efficiency

Quality gates and artifacts stay intact. The savings come from writing work into files that humans read, while the chat carries only status. This applies to `/wsa-feature`, every phase worker, role agents, and E&R loops.

## Chat vs artifacts
| Audience | Deliverable | Chat |
| --- | --- | --- |
| Human | `spec.md`, `plan.md`, `tasks.md`, `reviews/*`, `docs/evidence/WSA-nn/` | Phase status, paths, verdict, up to 5 blockers |
| Parent | Worker envelope | Same. Never child transcripts. |
| Worker | Assigned artifacts and rubric | Envelope only |

Never in chat:
- artifact bodies or diffs;
- rubric tables or iteration logs;
- build or test logs (save them under `FEATURE_DIR/.scratchpad/` and cite the path);
- reasoning.

## Scratchpad
Workers may reason in `FEATURE_DIR/.scratchpad/<phase>-<worker>.md`. Never commit it, and never pass it to a sibling worker. The parent never loads it.

## Progressive reads (workers)
1. Check the artifact's generated `## Index` for the heading that covers the assigned ids.
2. Grep that heading text, then `Read` only that line range.
3. For code under `src/`, run a graphify query on the context pack's `GRAPH:` first ([../rules/graphify.md](../rules/graphify.md)). Otherwise, use Grep/Glob scoped to `owned_paths` and their direct dependencies first. Read whole files only when they are under 200 lines, or when the boundaries are still unclear after two searches.
4. Large generated or binary outputs never enter context: MSBuild logs, `.rc` compiler output, TRX, screenshots. Use `Select-String` for `error`/`warning`/`Failed` lines and cite the log path.

## Generated indexes
After writing `spec.md`, `plan.md`, `tasks.md`, `test-profile.md` or `acceptance-tests.md`, run:
```powershell
pwsh -File .agent/workflow/scripts/Update-ArtifactIndex.ps1 -Path <artifact>
```
The anchors are heading text, so prose edits do not invalidate them. Whoever writes the artifact next re-runs the script.

## Ask before acting
| Situation | Action |
| --- | --- |
| Ambiguous scope, several valid layer placements, harness gap | Ask and stop |
| Clarify questions | Present them all at once and wait |
| Analyze remediation | Propose a plan; apply only after approval |
| Incomplete checklist at implement | Ask yes or no |
| Deviation from spec or plan, or an edit outside `owned_paths` | Ask before proceeding |

### Deterministic retry (once)
One automatic retry, without asking, for:
- an MSBuild/cl/link/rc error with file:line;
- a single failing test with expected vs actual;
- an analyzer warning-as-error on a changed file.

Fix only what is cited. A second failure, or any ambiguity, returns `blocked`. Gate NO-GOs and design choices never qualify.

## Phase specifics
- sdd-plan: resolve research inline in one `research.md` pass. No research subagents.
- sdd-specify: its validation loop stays in the spec and checklist files. Chat gets the checklist pass count and any questions.
- sdd-analyze: the report goes to `reviews/analyze-YYYY-MM-DD.md`. Chat gets the critical/high counts and the path.
- sdd-implement: chat gets the task ids done, the files touched, the verify status and the commit sha.
- E&R: verdicts go to `reviews/er-<stem>-<NN>.md`. Exit early on iteration 1 when it is approved with no important or minor items.

## Anti-patterns
- Pasting artifacts or build logs into chat.
- Self-approving clarifications or architecture choices.
- Spawning parallel explorers without approval.
- Reading whole solution or project files when one ItemGroup is needed.
- Committing or forwarding `.scratchpad/`.
