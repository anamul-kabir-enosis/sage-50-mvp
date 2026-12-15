# Prepare workspace (`intake.prepare_workspace`)

Copies the graphify graph of `src/` from the main checkout into the feature worktree, so every worker of the run can query it. A git worktree checks out tracked files only, and `graphify-out/` is ignored, so the graph stays on the main checkout until this step copies it.

`kind: script`. The parent runs it directly after `intake.workflow_approve` is approved. It is never a Task dispatch. It never blocks the run.

## When to run
| Trigger | Command |
| --- | --- |
| The run reaches `intake.prepare_workspace` (enabled when `config.json` → `graphify.enabled` is true) | `Initialize-FeatureGraph.ps1 -FeatureDir <fd>` |
| Resume, and the worktree has no `src/graphify-out/graph.json` | the same command |
| The worktree was re-created (`New-FeatureWorktree.ps1 -Branch`) | the same command |
| The operator runs `/prepare-workspace` on an active feature | the same command |
| After a commit that changed code under `src/` in the worktree | `Update-FeatureGraph.ps1 -FeatureDir <fd>` ([rules/graphify.md](../../rules/graphify.md)) |

## Inputs
| Field | Source |
| --- | --- |
| `repo_root`, `worktree`, `branch` | `FEATURE_DIR/workflow.json` |
| Scopes and output folder | `config.json` → `graphify.scopes` (`["src"]`), `graphify.out_dir` (`graphify-out`) |
| Source graph | `<repo_root>/src/graphify-out/` on the main checkout, as it is on disk |

## Run
From the main checkout:
```powershell
pwsh -File .agent/workflow/scripts/Initialize-FeatureGraph.ps1 -FeatureDir <fd>
```
Options:
- `-WhatIf`: print the resolved paths, copy nothing, write nothing.
- `-Force`: replace a graph that already exists in the worktree.
- `-Update`: run `graphify update .` in the worktree scope after the copy.

Do not pass `-Update` at intake by default. The copy is already the incremental baseline (`graph.json`, the manifest and the AST cache). At intake the worktree normally matches the commit the main graph was built from, so an update would scan every file and find nothing. Pass `-Update` only when the main graph is known to be older than the worktree, for example after the base branch moved and `Update-FeatureGraph.ps1 -Build` was not run on the main checkout.

## What the script does
For each scope:
1. Resolve the source `<repo_root>/<scope>/graphify-out` and the destination `<worktree>/<scope>/graphify-out`.
2. Skip the scope when the main checkout has no `graph.json`, or when the worktree has no `<scope>` folder.
3. Keep an existing worktree graph (`present`) unless `-Force` is passed.
4. Copy the whole `graphify-out` folder (graph, manifest, cache).
5. With `-Update`, run `graphify update .` in the worktree scope.

Then it writes `FEATURE_DIR/graphify-scopes.json` and regenerates `context-pack.md`, whose `GRAPH:` line gives every worker the graph path.

```json
{
  "prepared_at": "2026-12-16T09:00:00Z",
  "repo_root": "C:/…/Sources",
  "worktree": "C:/…/Sources/.worktrees/wsa-09-posting-dll",
  "branch": "wsa-09-posting-dll",
  "status": "ready",
  "graph": "C:/…/.worktrees/wsa-09-posting-dll/src/graphify-out/graph.json",
  "scopes": [
    { "scope": "src", "main_graph": "…/src/graphify-out/graph.json", "worktree_scope": "…/src",
      "worktree_graph": "…/src/graphify-out/graph.json", "status": "seeded", "reason": null, "update": "skipped" }
  ]
}
```

Scope `status` is one of `seeded`, `present`, `skipped`, `disabled` or `whatif`. `update` is `skipped`, `updated`, `update_failed` or `graphify_not_on_path`.

## Failure policy
| Outcome | Run |
| --- | --- |
| The main checkout has no graph | Continue. `status: skipped`, context pack `GRAPH: none`. Tell the operator once: build it with `Update-FeatureGraph.ps1 -Build` on the main checkout. |
| The worktree does not ignore `src/graphify-out/` (its base branch predates the `graphify-out/` line in `.gitignore`) | Continue without copying: an unignored graph would be untracked files outside `owned_paths` and block every commit. `status: skipped`. |
| `graphify` is not on PATH | Continue. The copy is still valid for agents that have graphify; agents without it use grep. |
| The copy throws | Continue. Report the error in the status block; agents use grep. |

## After the step
Append history as for any unit:
```powershell
pwsh -File .agent/workflow/scripts/Add-WorkflowHistory.ps1 -FeatureDir <fd> -Phase intake.prepare_workspace -Skill parent -SetCurrentPhase <next enabled step>
```

## Return shape
```text
status: ready | partial | skipped
graphify_scopes_path: <FEATURE_DIR>/graphify-scopes.json
graph: <worktree graph path> | none
critical_gaps: [one line per skipped scope]
```
