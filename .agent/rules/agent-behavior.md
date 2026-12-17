# Agent Behavior

## Response style
- No preamble, filler, task restatement, or closing summary.
- Reply with code, paths, or direct answers.
- **No reasoning in chat.** Status, paths, and verdicts only. Workflow workers write reasoning to `FEATURE_DIR/.scratchpad/` (see [token-efficiency.md](../workflow/token-efficiency.md)). Never commit the scratchpad.
- **wsa-feature workers:** deliverables live in feature artifacts and `reviews/`. Chat gets phase status and paths. The parent orchestrator dispatches `wsa-worker` subagents for pipeline phases and never runs specify, clarify, plan, implement, or E&R inline. An enabled human gate is a hard stop until the operator records approve or skip.

## Architecture first
- Read [constitution.md](../constitution.md) § I before any design or code change.
- Use only the required technology for each layer. Never introduce a forbidden substitute, even as a "temporary" step.

## Comments
- Do not remove or change existing comments unless the user asks.
- Do not add comments unless the user asks or one short comment explains non-obvious logic (for example an `AFX_MANAGE_STATE` reason or a lock order).

## Context and file reads
- Do not load files speculatively or in full without need.
- Default: under `src/`, a graphify query on the graph ([graphify.md](graphify.md)); elsewhere, grep or symbol search. Then `Read` the matched line ranges.
- Read a full file only when it is under 200 lines or two targeted searches did not find the section.
- Touch only the code that the task needs.

## Build
- Build only when a task, verify step, or the user asks.
- Use `build/build.ps1` with quiet verbosity. Never call `dotnet build` on the solution: native and C++/CLI projects need Visual Studio MSBuild.
