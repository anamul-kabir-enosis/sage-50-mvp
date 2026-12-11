# Traceability: WSA-01 — Repository bootstrap and agentic workflow conventions

<!--
Written from .agent/workflow/templates/traceability-template.md.
Issue #2 cites no CO-/MD-/IN-/AC-/T id, so the Requirement column holds the FR id of the WSA-01 spec, followed by "#2 AC<k>" where the row proves acceptance criterion k of issue #2 (docs/traceability/README.md).
The Pester NUnit XML exports no tags: the rows below map each Pester test name to its scenario or test id.
-->

**Issue**: #2 | **Branch**: `wsa-01-repository-bootstrap-agentic-workflow` | **Candidate**: `13a1ae974e116bf32923a543609da5e50b8257ce` (last commit before the refine evidence commit; the tool and its tests are unchanged since it)

| Requirement | Scenario | Test | Evidence |
| --- | --- | --- | --- |
| FR-001; #2 AC1 | US1-AC1 | Manual: reviewer read of the conformance table against issue #2 and constitution Principle I | § Not automated (`CLAUDE.md`) |
| FR-002 | US1-AC2 | Manual: reviewer diff of the pre-WSA-01 pointers; every link resolves | § Not automated (`CLAUDE.md`) |
| FR-003; #2 AC1 | US1-AC3 | Manual: reviewer read of the file-ownership section | § Not automated (`CLAUDE.md`) |
| FR-004; #2 AC1 | US1-AC4 | Manual: reviewer read of the originality section and fixture names | § Not automated (`CLAUDE.md`) |
| FR-005, FR-006; #2 AC1 | US1-AC5 | Manual: reviewer read of the six DoD items and the evidence and traceability paths | § Not automated (`CLAUDE.md`) |
| FR-007 | US1-AC6 | Manual: reviewer read of the build and test commands marked placeholder until WSA-02 | § Not automated (`CLAUDE.md`) |
| FR-008 | US1-AC7 | Manual: reviewer read of the `AGENTS.md` pointer | § Not automated (`AGENTS.md`) |
| FR-003 | US1-AC8 | Manual: reviewer read of the `### WSA-nn` append blocks | § Not automated (`CLAUDE.md`) |
| FR-009; #2 AC5 | US2-AC1 | SHA-256 of `git cat-file blob HEAD:docs/spec/workshop-accounting-mvp-specification.md` = `3b90b452…bfee2d9` (line `committed-blob`) | `docs/evidence/WSA-01/spec-sha256.txt` |
| FR-010; #2 AC5 | US2-AC2 | Fresh clone with `core.autocrlf=true`, checkout of the branch, file SHA-256 = `3b90b452…bfee2d9` (line `fresh-clone (core.autocrlf=true)`) | `docs/evidence/WSA-01/spec-sha256.txt` |
| FR-011 | US2-AC3 | `git ls-files docs .github tools`: `docs/spec/` lists only `README.md` and the spec; no training-guide-derived file | `docs/evidence/WSA-01/ls-files.txt` |
| FR-012; #2 AC2 | US3-AC1 | Manual: reviewer read of the pick-up section | § Not automated (`docs/agentic-workflow.md`) |
| FR-013; #2 AC2 | US3-AC2 | Manual: reviewer read of the seven phases and the `.agent` step map | § Not automated (`docs/agentic-workflow.md`) |
| FR-015; #2 AC2 | US3-AC3 | Manual: reviewer read of the contract-change section (WSA-99 → WSA-02) | § Not automated (`docs/agentic-workflow.md`) |
| FR-016; #2 AC2 | US3-AC4 | Manual: reviewer read of the merge order and the rebase on `developemnt` | § Not automated (`docs/agentic-workflow.md`) |
| FR-018; #2 AC2 | US3-AC5 | Manual: reviewer walk of the WSA-99 worked example | § Not automated (`docs/agentic-workflow.md`) |
| FR-019, FR-020 | US3-AC6 | Manual: reviewer walk of every name against `.agent/workflow/config.json` and `.agent/rules` (SC-005) | § Not automated (`docs/agentic-workflow.md`) |
| FR-024, FR-039; #2 AC3 | US4-AC1 | `tools/tests/ready-tickets.Tests.ps1` / `ready-tickets › DryRun` / `DryRun_AllDependenciesClosed_ListsUnblockAndEditsNothing` | `docs/evidence/WSA-01/pester-red.xml`, `docs/evidence/WSA-01/pester-green.xml`, `docs/evidence/WSA-01/verify/pester-final.xml` |
| FR-022, FR-039 | US4-AC2 | `tools/tests/ready-tickets.Tests.ps1` / `ready-tickets › DryRun` / `DryRun_DependencyOpen_ReportsStillBlockedByOpenIssue` | `docs/evidence/WSA-01/pester-red.xml`, `docs/evidence/WSA-01/pester-green.xml`, `docs/evidence/WSA-01/verify/pester-final.xml` |
| FR-021, FR-039 | US4-AC3 | `tools/tests/ready-tickets.Tests.ps1` / `ready-tickets › DryRun` / `DryRun_BlocksIssuesOpen_IgnoresBlocksAndUnblocks` | `docs/evidence/WSA-01/pester-red.xml`, `docs/evidence/WSA-01/pester-green.xml`, `docs/evidence/WSA-01/verify/pester-final.xml` |
| FR-022, FR-039 | US4-AC4 | `tools/tests/ready-tickets.Tests.ps1` / `ready-tickets › DryRun` / `DryRun_DependsOnNone_Unblocks` | `docs/evidence/WSA-01/pester-red.xml`, `docs/evidence/WSA-01/pester-green.xml`, `docs/evidence/WSA-01/verify/pester-final.xml` |
| FR-023, FR-039 | US4-AC5 | `tools/tests/ready-tickets.Tests.ps1` / `ready-tickets › LiveRun` / `LiveRun_NoDependsOnLine_ReportsUnparseableAndEditsNothing` | `docs/evidence/WSA-01/pester-red.xml`, `docs/evidence/WSA-01/pester-green.xml`, `docs/evidence/WSA-01/verify/pester-final.xml` |
| FR-022, FR-039 | US4-AC6 | `tools/tests/ready-tickets.Tests.ps1` / `ready-tickets › LiveRun` / `LiveRun_DependencyNotFound_ReportsStillBlockedAndEditsNothing` | `docs/evidence/WSA-01/pester-red.xml`, `docs/evidence/WSA-01/pester-green.xml`, `docs/evidence/WSA-01/verify/pester-final.xml` |
| FR-024, FR-039 | US4-AC7 | `tools/tests/ready-tickets.Tests.ps1` / `ready-tickets › LiveRun` / `LiveRun_OneReadyOneBlocked_SwapsLabelsOnReadyIssueOnly` | `docs/evidence/WSA-01/pester-red.xml`, `docs/evidence/WSA-01/pester-green.xml`, `docs/evidence/WSA-01/verify/pester-final.xml` |
| FR-024, FR-039 | US4-AC8 | `tools/tests/ready-tickets.Tests.ps1` / `ready-tickets › LiveRun` / `LiveRun_AfterSwapWithNoNewClosure_UnblocksNothing` | `docs/evidence/WSA-01/pester-red.xml`, `docs/evidence/WSA-01/pester-green.xml`, `docs/evidence/WSA-01/verify/pester-final.xml` |
| FR-025, FR-039 | US4-AC9 | `tools/tests/ready-tickets.Tests.ps1` / `ready-tickets › LiveRun` / `LiveRun_GhNotAuthenticated_FailsWithLoginHintAndEditsNothing` | `docs/evidence/WSA-01/pester-red.xml`, `docs/evidence/WSA-01/pester-green.xml`, `docs/evidence/WSA-01/verify/pester-final.xml` |
| FR-021, FR-039 | US4-AC10 | `tools/tests/ready-tickets.Tests.ps1` / `ready-tickets › DryRun` / `DryRun_IssueNumberAfterBlocks_IsNotADependency` | `docs/evidence/WSA-01/pester-red.xml`, `docs/evidence/WSA-01/pester-green.xml`, `docs/evidence/WSA-01/verify/pester-final.xml` |
| FR-027; #2 AC4 | US5-AC1 | Manual: GitHub file view of the agent task form on the PR branch | § Not automated (`.github/ISSUE_TEMPLATE/agent-task.yml`) |
| FR-028; #2 AC4 | US5-AC2 | Manual: GitHub file view of the contract-change form on the PR branch | § Not automated (`.github/ISSUE_TEMPLATE/contract-change.yml`) |
| FR-029; #2 AC4 | US5-AC3 | Manual: PR body view and read against `.agent/rules/pr-description-format.md` | § Not automated (`.github/pull_request_template.md`) |
| FR-021, FR-027 | US5-AC4 | `tools/tests/ready-tickets.Tests.ps1` / `ready-tickets › DryRun` / `DryRun_IssueFormDependsOnSection_ReadsEveryListedDependency` | `docs/evidence/WSA-01/pester-red.xml`, `docs/evidence/WSA-01/pester-green.xml`, `docs/evidence/WSA-01/verify/pester-final.xml` |
| FR-030 | US6-AC1 | Nine sample paths and an evidence probe; `git status --porcelain --untracked-files=all` lists only the probe; `git check-ignore -v` hits `specs/`, `.worktrees/`, `.claude/`, `.scratchpad/` | `docs/evidence/WSA-01/status-samples.txt` |
| FR-031 | US6-AC2 | `git check-attr text eol` on `.rc`, `.vcxproj`, `.sln`, `.cmd`, `.bat` (CRLF) and `.ps1`, `.psm1`, `.psd1`, `.sh`, `.sql` (LF) | `docs/evidence/WSA-01/check-attr.txt` |
| FR-031 | US6-AC3 | `git add --renormalize .` then `git status --porcelain`: no path outside the owned paths modified | `docs/evidence/WSA-01/renormalize.txt` |
| FR-032 | US6-AC4 | Manual: reviewer read of the C++ and C# sections of `.editorconfig` | § Not automated (`.editorconfig`) |
| FR-033 | US6-AC5 | Manual: reviewer read of the repository home page README | § Not automated (`README.md`) |
| FR-034 | US7-AC1 | `git ls-files docs`: README stubs in `docs/decisions/`, `docs/traceability/`, `docs/evidence/`, `docs/spec/` and `docs/decisions/0000-template.md` | `docs/evidence/WSA-01/ls-files.txt` |
| FR-035 | US7-AC2 | Manual: reviewer read of the provenance columns and origin values | § Not automated (`docs/provenance.md`) |
| FR-036 | US7-AC3 | Manual: reviewer compare of the column rows with `.agent/workflow/templates/traceability-template.md` | § Not automated (`docs/traceability/README.md`) |
| FR-037; #2 AC3 | US7-AC4 | Dry-run evidence block (plan § Verification): header line, then the tool output; traceability completeness in § Not automated | `docs/evidence/WSA-01/ready-tickets-dryrun.txt`, `docs/traceability/WSA-01.md` |
| FR-024, FR-025 | T-W1 | `tools/tests/ready-tickets.Tests.ps1` / `ready-tickets › LiveRun` / `LiveRun_RemoveLabelFailsOnFirstReadyIssue_ReportsPartialAndStops` | `docs/evidence/WSA-01/pester-red.xml`, `docs/evidence/WSA-01/pester-green.xml`, `docs/evidence/WSA-01/verify/pester-final.xml` |
| FR-024 | T-W2 | `tools/tests/ready-tickets.Tests.ps1` / `ready-tickets › LiveRun` / `LiveRun_AddLabelFails_ReportsFailedAndSkipsRemove` | `docs/evidence/WSA-01/pester-red.xml`, `docs/evidence/WSA-01/pester-green.xml`, `docs/evidence/WSA-01/verify/pester-final.xml` |
| FR-024 | T-W3 | `tools/tests/ready-tickets.Tests.ps1` / `ready-tickets › LiveRun` / `LiveRun_IssueHoldsBothLabels_ConvergesToAgentReady` | `docs/evidence/WSA-01/pester-red.xml`, `docs/evidence/WSA-01/pester-green.xml`, `docs/evidence/WSA-01/verify/pester-final.xml` |
| FR-025 | T-W4 | `tools/tests/ready-tickets.Tests.ps1` / `ready-tickets › LiveRun` / `LiveRun_AgentReadyLabelMissing_FailsWithoutEdits` | `docs/evidence/WSA-01/pester-red.xml`, `docs/evidence/WSA-01/pester-green.xml`, `docs/evidence/WSA-01/verify/pester-final.xml` |
| FR-021 | T-R1 | `tools/tests/ready-tickets.Tests.ps1` / `ready-tickets › DryRun` / `DryRun_IssueListAtLimit_FailsNotAllExamined` | `docs/evidence/WSA-01/pester-red.xml`, `docs/evidence/WSA-01/pester-green.xml`, `docs/evidence/WSA-01/verify/pester-final.xml` |
| FR-021 | T-R2a | `tools/tests/ready-tickets.Tests.ps1` / `ready-tickets › Arguments` / `Repo_Malformed_FailsWithoutGhCalls` | `docs/evidence/WSA-01/pester-red.xml`, `docs/evidence/WSA-01/pester-green.xml`, `docs/evidence/WSA-01/verify/pester-final.xml` |
| FR-021 | T-R2b | `tools/tests/ready-tickets.Tests.ps1` / `ready-tickets › Arguments` / `Repo_Omitted_FailsWithoutPromptOrGhCalls` | `docs/evidence/WSA-01/pester-red.xml`, `docs/evidence/WSA-01/pester-green.xml`, `docs/evidence/WSA-01/verify/pester-final.xml` |
| FR-021 | T-P1 | `tools/tests/ready-tickets.Tests.ps1` / `ready-tickets › DryRun` / `DryRun_DependsOnWordsInProse_AreNotADependsOnLine` | `docs/evidence/WSA-01/pester-red.xml`, `docs/evidence/WSA-01/pester-green.xml`, `docs/evidence/WSA-01/verify/pester-final.xml` |
| FR-021, FR-023 | Plain board line (supporting) | `tools/tests/ready-tickets.Tests.ps1` / `ready-tickets › DryRun` / `DryRun_PlainDependsOnLine_ReadsDependencies`. Characterisation test: it also passes on the parser before f7bcd8c, so no RED exists for it | `docs/evidence/WSA-01/pester-green.xml`, `docs/evidence/WSA-01/verify/pester-final.xml` |
| FR-021, FR-023 | Prose line before the board line (supporting) | `tools/tests/ready-tickets.Tests.ps1` / `ready-tickets › DryRun` / `DryRun_ProseLineStartsWithDependsOn_ReadsLaterBoardLine`. The only one of the three convergence tests that failed before the parser fix f7bcd8c | `docs/evidence/WSA-01/pester-green.xml`, `docs/evidence/WSA-01/verify/pester-final.xml` |
| FR-021, FR-023 | Unreadable Depends on value (supporting) | `tools/tests/ready-tickets.Tests.ps1` / `ready-tickets › DryRun` / `DryRun_DependsOnValueUnreadable_ReportsUnparseable`. Characterisation test: it also passes on the parser before f7bcd8c, so no RED exists for it | `docs/evidence/WSA-01/pester-green.xml`, `docs/evidence/WSA-01/verify/pester-final.xml` |
| FR-023, FR-026 | URL in a title and an unreadable Depends on value (supporting) | `tools/tests/ready-tickets.Tests.ps1` / `ready-tickets › DryRun` / `DryRun_TitleAndUnreadableValueHoldUrl_PrintsUrlPlaceholder`: both print `<url>`. Failed before the `Get-SafeText` fix (refine iteration 1) | `docs/evidence/WSA-01/verify/pester-final.xml` |
| FR-024, FR-026 | SC-003, SC-004 | Real dry run against `<owner/repo>` with the refined tool (after the parser fix f7bcd8c and the output sanitising; recaptured 2026-12-10T23:27Z UTC): exit 0, elapsed under 60 s in the header line; label snapshots before and after are identical and hold label name, color and description only (no GitHub node id); every open `status:blocked` issue appears once | `docs/evidence/WSA-01/ready-tickets-dryrun.txt`, `docs/evidence/WSA-01/labels-before.json`, `docs/evidence/WSA-01/labels-after.json` |
| FR-038 | SC-006 | `git ls-files docs .github tools`; `git diff --name-only developemnt...HEAD -- docs` against the research R14 allow-list; `Test-OwnedPaths.ps1` reports zero violations | `docs/evidence/WSA-01/ls-files.txt`, `docs/evidence/WSA-01/docs-diff.txt`, `docs/evidence/WSA-01/owned-paths.txt` (`ls-files.txt` and `owned-paths.txt` refreshed at the refine candidate) |
| FR-039 | Pester version (ARC009) | The Pester version that `tools/tests/Invoke-ToolTests.ps1` loads (`Import-Module Pester -MinimumVersion 5.0`) | `docs/evidence/WSA-01/pester-version.txt` |
| FR-039 | Final verify (`implement.verify` batch `final`) | `pwsh -NoProfile -File tools/tests/Invoke-ToolTests.ps1` at the candidate: exit 0, 23 passed, 0 failed, 0 skipped. Build gate N/A (D2); the engine verify for tag `none` runs nothing (D3, CC-1), so this is the observed run | `docs/evidence/WSA-01/verify/pester-final.xml`, `docs/evidence/WSA-01/verify/pester-final.log` |

## Not automated

| Requirement | Scenario | Manual evidence |
| --- | --- | --- |
| FR-001; #2 AC1 | US1-AC1 | Read `CLAUDE.md` § Architecture conformance against the nine issue #2 rows and the 11 rows of constitution Principle I, including the issue #2 additions. SC-008 elapsed time: pending. Reviewer: pending. Date: pending. |
| FR-002 | US1-AC2 | Diff the pre-WSA-01 `CLAUDE.md` lines against the branch; every pointer and always-on import is unchanged and resolves. Reviewer: pending. Date: pending. |
| FR-003; #2 AC1 | US1-AC3 | Read `CLAUDE.md` § File ownership. SC-008 elapsed time: pending. Reviewer: pending. Date: pending. |
| FR-004; #2 AC1 | US1-AC4 | Read `CLAUDE.md` § Originality and the fixtures ALDER, BIRCH, C100, V200, P300, SI-1001. SC-008 elapsed time: pending. Reviewer: pending. Date: pending. |
| FR-005, FR-006; #2 AC1 | US1-AC5 | Read `CLAUDE.md` § Definition of Done (six items) and § Evidence and traceability. SC-008 elapsed time: pending. Reviewer: pending. Date: pending. |
| FR-007 | US1-AC6 | Read `CLAUDE.md` § Build and test commands: every command marked placeholder until WSA-02. Reviewer: pending. Date: pending. |
| FR-008 | US1-AC7 | Read `AGENTS.md`: it names `CLAUDE.md` as the single source and copies no rule. Reviewer: pending. Date: pending. |
| FR-003 | US1-AC8 | Read `CLAUDE.md` § Ticket-specific additions: headings `### WSA-02` to `### WSA-21` and the append-only rule. Reviewer: pending. Date: pending. |
| FR-012; #2 AC2 | US3-AC1 | Read `docs/agentic-workflow.md` pick-up section. Reviewer: pending. Date: pending. |
| FR-013; #2 AC2 | US3-AC2 | Read the seven phases in order and the `.agent` step of each. Reviewer: pending. Date: pending. |
| FR-015; #2 AC2 | US3-AC3 | Read the contract-change section and its WSA-99 → WSA-02 example. Reviewer: pending. Date: pending. |
| FR-016; #2 AC2 | US3-AC4 | Read the merge-order section: dependency order, rebase on `developemnt`, PR base `developemnt`. Reviewer: pending. Date: pending. |
| FR-018; #2 AC2 | US3-AC5 | Walk the WSA-99 worked example: every phase appears once. Reviewer: pending. Date: pending. |
| FR-019, FR-020 | US3-AC6 | Walk every branch, folder, label and file name against `.agent/workflow/config.json` and `.agent/rules` (SC-005). Reviewer: pending. Date: pending. |
| FR-014 | US3 check list (T020, T026) | Read the PR phase of `docs/agentic-workflow.md`: `Closes #<issue>` and the label `agent:review`. Reviewer: pending. Date: pending. |
| FR-017 | US3 check list (T020, T026) | Read the Definition of Done of `docs/agentic-workflow.md`: the same six items as `CLAUDE.md`. Reviewer: pending. Date: pending. |
| FR-027; #2 AC4 | US5-AC1 | GitHub file view of `.github/ISSUE_TEMPLATE/agent-task.yml` on the PR branch renders with zero errors (SC-007). Forms go live only from the default branch `main` (gap 4). Interim rules until CC-2 (operator-owned) lands: the *Goal* field keeps the board line `> **Depends on:** …`, and the *Owned paths* field holds `- **Owns:**` lines with backticked globs, because intake reads neither form section (`docs/agentic-workflow.md` § Differences from the issue text). Reviewer: pending. Date: pending. |
| FR-028; #2 AC4 | US5-AC2 | GitHub file view of `.github/ISSUE_TEMPLATE/contract-change.yml` on the PR branch renders with zero errors (SC-007; gap 4). Reviewer: pending. Date: pending. |
| FR-029; #2 AC4 | US5-AC3 | PR body view of `.github/pull_request_template.md` and read against `.agent/rules/pr-description-format.md` (SC-007; gap 4). Reviewer: pending. Date: pending. |
| FR-032 | US6-AC4 | Read the `[*.{c,cpp,h,hpp,inl}]` and `[*.cs]` sections of `.editorconfig`: indent, charset, final newline. Reviewer: pending. Date: pending. |
| FR-033 | US6-AC5 | Read `README.md`: project name, links to the spec, `CLAUDE.md` and the lifecycle; no commercial product name, text or artwork. Reviewer: pending. Date: pending. |
| FR-035 | US7-AC2 | Read `docs/provenance.md`: columns `Source file group`, `Origin`, `License`, `Ticket`; every origin is one of the three values. Reviewer: pending. Date: pending. |
| FR-036 | US7-AC3 | Compare the column rows of `docs/traceability/README.md` with `.agent/workflow/templates/traceability-template.md`. Reviewer: pending. Date: pending. |
| FR-037; #2 AC3 | US7-AC4 | Traceability completeness: this file maps every `US<n>-AC<m>` of the WSA-01 spec to its evidence or to a manual check, and each Requirement cell holds the FR id and `#2 AC<k>` where one applies. Reviewer: pending. Date: pending. |
| Build gate | Debug and Release x86 build | N/A (D2: build.ps1 arrives with WSA-02; no build inputs changed). Accepted by: pending. Date: pending. |
