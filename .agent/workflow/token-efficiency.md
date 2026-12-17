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

## Where the cost is
Measured on the finished WSA runs: implement waves 27%, the parent re-reading its own context 25%, E&R loops 21%, reviews about 10%. Worker start-up (tool schemas) cost an estimated 9–15% across all of them. The rules below aim at these.

| Rule | Enforced by |
| --- | --- |
| The parent dispatches paths, not text, and makes one script call per unit | `Complete-Unit.ps1`, `Get-ExecutionUnits.ps1` |
| The parent starts again at phase boundaries | `fresh_session` in `Complete-Unit.ps1`; `config.json` → `session_boundaries` |
| An implement worker reads its wave brief, not spec, tasks, plan and acceptance tests | `New-WaveBrief.ps1` |
| Builds and tests return PASS or FAIL and the error lines | `Invoke-Verify.ps1` |
| The spec stays under 32 KB | `config.json` → `artifact_limits_kb`, `Update-ArtifactIndex.ps1` |
| One evaluation, one review pass | `risk-tiers.json` → `er_max_iterations`, `review_passes` |
| Workers have seven tools and run on Sonnet | `.agent/agents/wsa-worker.md` |

Measure each finished run: `Measure-FeatureRun.ps1 -FeatureDir <fd> -CompareTo <earlier fd>`. It writes `reviews/run-metrics.json`. Use it before adding a step, a reviewer or a graphify scope.

## Scratchpad
Workers may reason in `FEATURE_DIR/.scratchpad/<phase>-<worker>.md`. Never commit it, and never pass it to a sibling worker. The parent never loads it.

## Progressive reads (workers)
1. Check the artifact's generated `## Index` for the heading that covers the assigned ids.
2. Grep that heading text, then `Read` only that line range.
3. For code under `src/`, run a graphify query on the context pack's `GRAPH:` first ([../rules/graphify.md](../rules/graphify.md)). Otherwise, use Grep/Glob scoped to `owned_paths` and their direct dependencies first. Read whole files only when they are under 200 lines, or when the boundaries are still unclear after two searches.
4. Large generated or binary outputs never enter context: MSBuild logs, `.rc` compiler output, TRX, screenshots. `Invoke-Verify.ps1` prints the result and the error lines; `Get-VerifyDigest.ps1 -Log <file>` does it for a log that already exists.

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
| Analyze finding that changes the spec, plan or owned paths | Return it with the exact change; apply only after approval |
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
- sdd-analyze: fixes task-level findings in the same pass. The report goes to `reviews/analyze-YYYY-MM-DD.md`. Chat gets the critical/high counts and the path.
- sdd-implement: chat gets the task ids done, the files touched, the verify status and the commit sha.
- E&R: verdicts go to `reviews/er-<stem>-<NN>.md`. Approved, or only minor items → no Refiner.

## Anti-patterns
- Pasting artifacts or build logs into chat.
- Self-approving clarifications or architecture choices.
- Spawning parallel explorers without approval.
- Reading whole solution or project files when one ItemGroup is needed.
- Committing or forwarding `.scratchpad/`.
- A coordinator worker between the parent and an evaluator or refiner.
- Re-running a review because the artifact changed after it passed.
