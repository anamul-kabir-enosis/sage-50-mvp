# Ticket lifecycle

Every ticket WSA-02 .. WSA-21 follows this lifecycle, whether a person or an agent works it. The `wsa-feature` workflow engine under `.agent/` runs it (`/wsa-feature #<issue>`, orchestrated by `.agent/workflow/wsa-feature-run.md`). The binding rules are in `CLAUDE.md`.

Names come from `.agent/workflow/config.json` and the `.agent/rules/` files. Where the ticket text of WSA-01 says something else, the engine applies, and *Differences from the issue text* states the difference. Commands show the repository as `<owner/repo>`; pass the real value on the command line only.

## Names at a glance

| Name | Value | Source |
| --- | --- | --- |
| Base (integration) branch | `developemnt` | `.agent/workflow/config.json` → `base_branch` |
| Release branch | `main` | not used for feature work |
| Feature branch | `wsa-<nn>-<slug>` (`<nn>` = two-digit ticket key from the issue title, not the issue number; `<slug>` = 2–4 kebab-case words) | `branch_format` `wsa-{nn}-{slug}`; `.agent/rules/feature-branch-format.md` |
| Worktree | `.worktrees/wsa-<nn>-<slug>/` | `worktree_root` |
| Feature folder | `specs/wsa-<nn>-<slug>/` (never committed) | `feature_dir_root`; `.agent/rules/no-commit-workflow-artifacts.md` |
| Evidence | `docs/evidence/WSA-nn/` | `CLAUDE.md` |
| Traceability | `docs/traceability/WSA-nn.md` | `.agent/workflow/templates/traceability-template.md` |
| Commit | `WSA-nn - <message>` | `.agent/rules/commit-message-format.md` |
| PR title | `WSA-nn - <title>` | `.agent/rules/pr-description-format.md` |

## Labels

| Label | Meaning | Set by | In `config.json` → `labels` |
| --- | --- | --- | --- |
| `status:blocked` | The ticket waits for its dependencies: at least one *Depends on* issue is open. | the instructor when filing; `tools/ready-tickets.ps1` removes it | no (board label) |
| `agent:ready` | Every *Depends on* issue is closed; the ticket can be picked up. | `tools/ready-tickets.ps1` | no (board label) |
| `agent:in-progress` | A workflow runs the ticket. | the engine at pick-up, after `intake.workflow_approve` | yes (`in_progress`) |
| `agent:review` | The ticket's PR is open. | `Complete-Feature.ps1 -Push` | yes (`review`) |
| `agent:blocked` | A running workflow is stuck and waits for the operator. | the engine on every stop | yes (`blocked`) |
| `contract-change` | An escalation issue that asks the owning ticket to change a file it owns. | the operator, with `.github/ISSUE_TEMPLATE/contract-change.yml` | no (issue label) |

- `agent:blocked` means a running workflow is stuck; `status:blocked` means the ticket waits for its dependencies. They are different labels with different owners.
- `status:blocked` and `agent:ready` are issue-board labels: `.agent/workflow/config.json` → `labels` does not define them. Only the instructor and the unblocking tool change them.
- An issue that carries `status:blocked` is not runnable, even if it also carries `agent:ready`.
- A label that does not exist on the repository yet is created once by the instructor before its first use.

## Pick-up

1. A ticket is **runnable** when every *Depends on* issue of the ticket is closed.
2. Board state: when `status:blocked` is still on the issue, ready-tickets has not run since the last dependency closed; run it first (see *Unblocking tool*), dry run before live.
3. Pick-up runs `/wsa-feature #<issue>`. Intake (`Invoke-Intake.ps1`, `New-FeatureWorktree.ps1`) fetches the latest `developemnt` and creates branch `wsa-<nn>-<slug>` from it, in its own worktree under `.worktrees/` (`.worktrees/wsa-<nn>-<slug>/`), with the feature folder `specs/wsa-<nn>-<slug>/`.
4. After the operator approves `intake.workflow_approve`, the engine sets `agent:in-progress` on the issue.
5. `main` is the release branch and is not used for feature work: never branch from it, rebase on it or target it.

## Phases

The seven phases run in this order: Understand → Plan → Implement → Verify → Evidence → Trace → PR. Each phase is performed by these pipeline steps (ids from the feature folder's `workflow.json` → `pipeline_steps`; disabled optional steps are skipped):

| Phase | Pipeline steps |
| --- | --- |
| Understand | `intake.profile`, `intake.worktree`, `intake.materialize`, `intake.workflow_approve`, `discovery.grill` (optional, off by default; replaces clarify), `discovery.specify`, `discovery.clarify`, `discovery.strategic_analysis` (optional, off by default), `discovery.refine_spec`, `discovery.spec_review`, `discovery.customer_review_spec` (gate-bound), `discovery.spec_signoff` |
| Plan | `design.plan`, `design.test_infra_detect`, `design.test_infra_proposal`, `design.architect_review`, `design.refine_plan`, `design.architecture_signoff` (then the plan-summary issue comment), `execution.tasks`, `execution.refine_tasks`, `execution.analyze`, `execution.start_implement`. At low and medium risk the sign-offs are off or asked together at `execution.start_implement`. |
| Implement | `implement.phase` (each wave with its red and green runs), `implement.converge` |
| Verify | `implement.verify` (batch final, after converge), `release.tech_lead_review`, `release.refine_code`, `release.ui_automation` |
| Evidence | `implement.verify` batch final, and the ticket's evidence tasks |
| Trace | `implement.verify` batch final, and the ticket's traceability tasks |
| PR | `release.merge_ready`, `release.customer_review_ux`, `release.ux_acceptance`, `release.open_pr` (`Complete-Feature.ps1`) |

### Understand
The agent reads the ticket (the GitHub issue: goal, *Depends on*, owned paths, acceptance criteria, verification block), the spec sections it cites in `docs/spec/workshop-accounting-mvp-specification.md`, and the contracts it consumes (files that earlier tickets own and have merged).
Produces: `spec.md` in the feature folder, with Gherkin scenarios `USn-ACm`, at most 32 KB, signed off at `discovery.spec_signoff`.

### Plan
`plan.md` in the feature folder is the authoritative plan.
After the architecture sign-off (`design.architecture_signoff`) the agent posts a short plan summary as an issue comment on the ticket. The post is manual today; automating it in the engine is a contract change on `.agent/`, not part of a feature ticket.
Produces: `plan.md`, `acceptance-tests.md`, `tasks.md`, and the operator's go at `execution.start_implement`.

### Implement
The agent edits owned paths only (`.agent/rules/file-ownership.md`), writes each test before its code, and commits once per wave as `WSA-nn - <message>`. `.agent/workflow/scripts/Test-OwnedPaths.ps1` runs before every commit; a violation blocks it.
Produces: product code and tests on the feature branch.

### Verify
The agent runs the ticket's verification block in `Debug|x86` and `Release|x86`, then the tech lead review. Build and test commands go through `build/build.ps1` (`-Configuration Debug` and `-Configuration Release`); they are placeholders until WSA-02 delivers the script (`CLAUDE.md` → *Build and test commands*).
Produces: passing test results and a merge-ready verdict.

### Evidence
The agent saves the outputs to `docs/evidence/WSA-nn/`; the engine's final verify copies its test result files to `docs/evidence/WSA-nn/verify/`. Evidence holds no user name, machine name or local path.
Produces: committed evidence files.

### Trace
The agent writes `docs/traceability/WSA-nn.md` from `.agent/workflow/templates/traceability-template.md`: one row per requirement and scenario, with its test and evidence file, plus the `## Not automated` table for manual checks.
Produces: the ticket's traceability file.

### PR
The agent opens the PR as described in *PR* below.
Produces: an open PR against `developemnt` and the label `agent:review`.

## PR

- Title: `WSA-nn - <title>`. The body starts with `Closes #<issue>`.
- `Complete-Feature.ps1` drafts `pr-body.md` in the feature folder from `.agent/workflow/templates/pr-body-template.md` and refuses while a placeholder is left or `Closes #<issue>` is missing.
- `Complete-Feature.ps1` and the git `pre-push` hook refuse a push when the tech lead review or the final verify is missing, failed or older than the pushed code, at every risk tier.
- The operator says yes before anything is pushed. Then `Complete-Feature.ps1 -Push` pushes the branch, opens the PR with base `developemnt`, and, only after the PR exists, adds `agent:review` and removes `agent:in-progress`.
- A PR opened by hand uses `.github/pull_request_template.md`; the person who opens it sets `agent:review` and removes `agent:in-progress`.
- The PR carries the provenance statement and links the evidence folder and the traceability file.
- Interim rule: `Closes #<issue>` closes an issue only on a merge into the default branch `main`. PRs merge into `developemnt`, so the instructor closes the issue by hand after the merge into `developemnt`, until the instructor decides otherwise (owner: instructor).

## Contract change

A ticket never edits a file it does not own, even when the change is small. Example: WSA-99 needs `build/build.ps1`, which WSA-02 owns, to accept a new test filter.

1. WSA-99 does not edit `build/build.ps1` on branch `wsa-99-example-widget`. `Test-OwnedPaths.ps1` would block the commit anyway.
2. WSA-99 opens a `contract-change` issue that names the owning ticket WSA-02, the file `build/build.ps1` and the needed change. When the engine runs the ticket, it asks first: only the operator decides to open the issue.
3. WSA-99 then stops (the run returns blocked and the issue gets `agent:blocked`), or it stubs the change behind an adapter inside its own owned paths and replaces the adapter after WSA-02 merges the change.

A ticket never adds a project to `Workshop.sln`, a project reference or a resource-ID range: those belong to WSA-02 and always need a contract change.

## Merge order

- PRs target `developemnt`, not `main`.
- PRs merge in dependency order: a ticket's PR merges only after the PRs of all its *Depends on* tickets have merged.
- A ticket rebases its branch on the latest `developemnt` before its final verification (`implement.verify` batch final): `git -C .worktrees/wsa-<nn>-<slug> fetch origin developemnt`, then `git -C .worktrees/wsa-<nn>-<slug> rebase origin/developemnt`. A rebase after the final verification means the verification runs again.
- Merging `developemnt` into `main` is a release, done by the instructor.

## Definition of Done

1. The build is clean (warnings-as-errors where configured).
2. The ticket's tests pass.
3. There are no edits outside owned paths.
4. Traceability and evidence are present.
5. The provenance statement is in the PR.
6. The debugger checkpoints are documented where the ticket asks for them.

## Re-entry

- On every stop (a gate rejected or deferred, a failed verify after its one retry, an ownership violation, a script failure) the engine sets `agent:blocked` on the issue, records the stop in `workflow-state.json` in the feature folder, and prints one line that says what unblocks the run. A failed implement wave stays uncommitted.
- To resume: remove the cause (answer the question, record the operator's decision, or wait until the contract change is merged and rebase), remove `agent:blocked`, then run `/wsa-feature #<issue>` again with `resume`.
- The engine reads `workflow-state.json`, runs `Sync-WorkflowRevisions.ps1` so that edits made while paused mark gates stale, and continues from the current phase with `Get-ExecutionUnits.ps1`. Phases already done are skipped; a stale human gate is asked again, and a stale review is named in the next gate brief.
- A missing worktree is re-attached with `New-FeatureWorktree.ps1 -Branch wsa-<nn>-<slug>`.

## Unblocking tool

`tools/ready-tickets.ps1` moves every open `status:blocked` issue whose *Depends on* issues are all closed to `agent:ready`.

```powershell
pwsh -NoProfile -File tools/ready-tickets.ps1 -Repo <owner/repo> -DryRun
pwsh -NoProfile -File tools/ready-tickets.ps1 -Repo <owner/repo>
```

- Always run with `-DryRun` first and read the decisions (`unblock`, `still blocked`, `unparseable`). The dry run changes no label.
- The tool reads the board line `> **Depends on:** #a, #b · **Blocks:** …` or, for an issue filed from the agent task form, its `### Depends on` section. `none` means no dependencies.
- A live run adds `agent:ready`, then removes `status:blocked`, issue by issue, and stops at the first failed write.

| Exit | Meaning |
| --- | --- |
| `0` | Run completed, also when nothing is ready or an issue is unparseable or blocked by a not-found issue. |
| `1` | Invalid arguments: `-Repo` missing, empty or not in `owner/repo` form. No GitHub call. |
| `2` | GitHub could not be queried (no `gh`, not authenticated, repository not accessible, list failed or at its limit, `agent:ready` label missing). No label changed. |
| `3` | A label write failed. The report names the issue and the call. |

- Re-running converges: an issue left half-done still carries `status:blocked`, so the next run finishes it.
- Rolling back a wrong unblock is manual: `gh issue edit <n> --repo <owner/repo> --add-label status:blocked --remove-label agent:ready`.

## Differences from the issue text

| Topic | WSA-01 issue text | Engine | Rule that applies |
| --- | --- | --- | --- |
| Base branch | branch from and rebase on `main` | `developemnt` (`.agent/workflow/config.json` → `base_branch`) | The engine: branch from, rebase on and target `developemnt`; `main` is the release branch. |
| Plan location | the plan is an issue comment | `plan.md` in the feature folder | `plan.md` is authoritative; a short plan summary is posted as an issue comment after the architecture sign-off (manual). |
| Labels | `status:blocked`, `agent:ready`, `agent:in-progress`, `agent:review`, `agent:blocked` | `.agent/workflow/config.json` → `labels` defines only `agent:in-progress`, `agent:review`, `agent:blocked` | `status:blocked` and `agent:ready` stay board labels, changed by the instructor and the unblocking tool. |
| Runnable rule | runnable when every *Depends on* issue is closed | intake warns about open dependencies | The issue rule applies. A still-present `status:blocked` means ready-tickets has not run yet: run it first. `status:blocked` wins over `agent:ready`. |
| Pick-up labels | pick-up moves the ticket to `agent:in-progress` | intake adds `agent:in-progress` and does not remove `agent:ready` | The engine; removing `agent:ready` at pick-up would be a contract change on `.agent/`. |
| PR label | the PR carries `agent:review` | `Complete-Feature.ps1 -Push` adds `agent:review` and removes `agent:in-progress` after the PR is created | The engine. |
| PR body | the PR body has `Closes #<issue>` | `Complete-Feature.ps1` writes it from `.agent/workflow/templates/pr-body-template.md` | The engine template; `.github/pull_request_template.md` serves PRs opened by hand. |
| Issue closing | `Closes #<issue>` closes the ticket | PRs merge into `developemnt`, and `Closes #` fires only on the default branch `main` | Interim: the instructor closes the issue after the merge into `developemnt` (owner: instructor). |
| Depends on in form-filed issues | issues are filed from the agent task form | intake reads only the board line `**Depends on:**` (`.agent/workflow/scripts/WorkflowLib.psm1`), not the form's `### Depends on` section | Keep the board line `> **Depends on:** … · **Blocks:** …` in the issue body until the engine reads the form section (a contract change on `.agent/`). |
| Owned paths in form-filed issues | the agent task form has an *Owned paths* field | intake reads only lines `- **Owns…:**` with backticked paths (`Get-WfOwnedPathsFromBody` in `.agent/workflow/scripts/WorkflowLib.psm1`), not bare globs under the form's `### Owned paths` section, and stops when it finds no owned path | Write each owned path in the form field as `` - **Owns:** `src/example/**` `` until the engine reads the form section. Extending `Get-WfOwnedPathsFromBody` to the `### Owned paths` section belongs to the same contract change on `.agent/` as *Depends on* (CC-2; owner: instructor). |
| Ignore rules | repository hygiene | `.gitignore` keeps `[Ll]og/`, `[Ll]ogs/`, `x86/` and `[Bb]in/` | These rules also hide source folders with those names: name source folders otherwise. `!docs/evidence/**` keeps evidence committable. |

## Worked example

Fictional ticket WSA-99 "Example widget" (issue #99), owned paths `src/managed/Workshop.Widgets/**` and `tests/managed/Workshop.Widgets.Tests/**`. Its issue body has the board line `> **Depends on:** #3 · **Blocks:** none`, and it starts with `status:blocked`.

Pick-up: issue #3 (WSA-02) closes. The instructor runs `pwsh -NoProfile -File tools/ready-tickets.ps1 -Repo <owner/repo> -DryRun`, sees `#99 unblock | [WSA-99] Example widget | depends on: #3 (closed)`, and runs it live: #99 now carries `agent:ready`. The agent runs `/wsa-feature #99`. Intake creates branch `wsa-99-example-widget` from the latest `developemnt`, the worktree `.worktrees/wsa-99-example-widget/` and the feature folder `specs/wsa-99-example-widget/`. The operator approves the run, and #99 gets `agent:in-progress`.

### Step 1 — Understand
The agent reads issue #99, the spec sections it cites and the WSA-02 build contract it consumes, and writes `specs/wsa-99-example-widget/spec.md` with scenarios US1-AC1 .. US1-AC3. The operator signs the spec off.

### Step 2 — Plan
The agent writes `specs/wsa-99-example-widget/plan.md`, the authoritative plan. After the architecture sign-off it posts a five-line plan summary as a comment on #99, then writes `acceptance-tests.md` and `tasks.md`. The operator approves the start of implementation.

### Step 3 — Implement
The agent writes the failing tests, then the code, inside `src/managed/Workshop.Widgets/**` and `tests/managed/Workshop.Widgets.Tests/**` only. `Test-OwnedPaths.ps1` reports zero violations, and the wave is committed as `WSA-99 - Add example widget list with code validation`. Had it needed a change to a WSA-02 file, it would have followed *Contract change*.

### Step 4 — Verify
The agent rebases `wsa-99-example-widget` on the latest `developemnt`, then runs the verification block of #99 in `Debug|x86` and `Release|x86` through `implement.verify` batch final. All tests pass, and the tech lead review returns merge-ready.

### Step 5 — Evidence
The final verify copies the test results to `docs/evidence/WSA-99/verify/unit-managed.trx`; the debugger checkpoint that #99 asks for is saved as `docs/evidence/WSA-99/debugger-checkpoint.md`.

### Step 6 — Trace
The agent writes `docs/traceability/WSA-99.md` with the row `| FR-001 | US1-AC1 | Workshop.Widgets.Tests/WidgetListTests/List_NewWidget_AppearsInList | docs/evidence/WSA-99/verify/unit-managed.trx |` and one row per other scenario.

### Step 7 — PR
`Complete-Feature.ps1` drafts the body, which starts with `Closes #99`, and the title `WSA-99 - Example widget`. After the operator's yes, `Complete-Feature.ps1 -Push` opens the PR against `developemnt`, adds `agent:review` and removes `agent:in-progress`. The PR merges after WSA-02's, and the instructor then closes #99.
