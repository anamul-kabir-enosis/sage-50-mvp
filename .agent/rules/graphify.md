# Graphify

The product code under `src/` (native, bridge and managed) has one graphify knowledge graph: `src/graphify-out/graph.json`. It is built from the code with tree-sitter (no LLM, nothing leaves the machine) and is not committed (`graphify-out/` is in `.gitignore`).

## Which graph
| Where you work | Graph |
| --- | --- |
| A feature run (context pack has `GRAPH:`) | The path on the context pack's `GRAPH:` line: the worktree copy `<WORKTREE>/src/graphify-out/graph.json` |
| A feature worktree without a context pack | `<worktree>/src/graphify-out/graph.json`, or `FEATURE_DIR/graphify-scopes.json` → `graph` |
| The main checkout | `src/graphify-out/graph.json` |

The scopes come from `.agent/workflow/config.json` → `graphify.scopes` (`src` only). Code outside `src/` (`tests/`, `db/`, `build/`, `tools/`) has no graph: use grep there.

## Query the graph first (mandatory under `src/`)
Before you use Read, Grep, Glob or Bash to explore code under `src/`, query the graph when it exists:
- `graphify query "<question>" --graph <graph>`: broad context (add `--dfs` to trace one path, `--budget <n>` to cap tokens).
- `graphify path "<A>" "<B>" --graph <graph>`: how two symbols connect, for example a WinForms form and a native posting call.
- `graphify explain "<symbol>" --graph <graph>`: what a node is and what touches it.

Then Read only the line ranges the graph pointed to.

`query` matches loosely. `explain` and `path` need a node's exact label: C# and C++ members are labelled `Class.Method()` (for example `SessionStatusService.GetState()`). When a name is refused, use the label from the candidate list it prints, or the `file::Class.Method()` form.

Use Read, Grep or Glob directly only when:
1. graphify already oriented you and you need to edit or debug specific lines; or
2. the graph does not exist (`GRAPH: none`, or no `graph.json` at the path); or
3. the question is about a file type the graph does not parse: `.rc`, `.vcxproj`, `.csproj`, `.props`, `.idl`, `.def`, resource and config files.

## What the graph does not show
The graph is parsed with the standard C++ and C# grammars (checked on graphify 0.9.130). It maps C# types, interfaces and their implementations, and plain C++ classes, functions, calls and includes, well. Keyword queries find both sides of a boundary when the names match, for example `IWorkshopSessionStatus` and the native session-status command. These are missing, so grep for them:

| Missing from the graph | Grep for |
| --- | --- |
| C++/CLI `ref class` types and their members in `src/bridge/` (for example `ViewHost`). Top-level bridge functions with native signatures are present. | the class name in `src/bridge/` |
| Exported declarations written `extern "C" WSA_*_API … f(…)` in headers. The definitions in `.cpp` files are present. | the function name |
| Shell → bridge calls: the shell binds bridge exports by name at run time (`BridgeProc<…>("WsBridge_OpenView")`). | the quoted export name in `src/native/` |
| Native → COM server activation (CLSID / `CoCreateInstance`). | the CLSID or interface name |
| MFC command routing: `ON_COMMAND(ID_…, OnX)` has no edge to `OnX`, so a handler shows no caller. | the command ID and the message map |
| Resources and project files (`.rc`, `resource.h` IDs, `.vcxproj`, `.csproj`). | the ID or file |

A cross-layer path that the graph returns can also be a name match, not a real call. Confirm each hop (C# → bridge → native, native command → COM service) by reading both ends before you rely on it.

## Subagents
This rule applies to you and to every subagent you start. Put this sentence and the `--graph <path>` in every subagent prompt that explores code under `src/`.

## After a code change
After a commit that changed files under `src/`, update the graph so the next query sees the change (AST only, no API cost):
```powershell
pwsh -File .agent/workflow/scripts/Update-FeatureGraph.ps1 -FeatureDir <FEATURE_DIR>   # feature worktree
pwsh -File .agent/workflow/scripts/Update-FeatureGraph.ps1                             # main checkout
```
The update is not part of the commit. A failed or skipped update never blocks a wave: report it as a note.

Never run graphify with the repository root as the scan root, and never commit `graphify-out/`.

## Building the main graph
Once per clone. Run it again now and then on the main checkout, so that your own queries there see current code:
```powershell
pwsh -File .agent/workflow/scripts/Update-FeatureGraph.ps1 -Build
```
`-Build` runs `graphify extract . --code-only` in each scope that has no graph yet, and `graphify update .` in the others. Each new feature worktree gets a copy of this graph at `intake.prepare_workspace`, updated to the worktree's code.

Use the `graphify` skill for anything beyond query, path, explain and update: a visual export, a wiki, or a full rebuild.
