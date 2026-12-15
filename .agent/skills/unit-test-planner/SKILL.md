---
name: unit-test-planner
description: Derive the exact set of missing unit tests for Workshop code — NUnit for managed C#, MS C++ unit tests for native and bridge code — with validation rules as first-class cases and no redundant tests, then optionally write them. Use when asked which unit tests a class or function needs, to plan unit coverage for a task, or to fill unit-test gaps.
---

# Unit Test Planner

Produce the minimal complete set of unit tests for the target code. Cover every behaviour once, add nothing redundant, and skip what is already tested.

## When to use
- "What unit tests does X need?", "plan unit tests for this task", "fill the coverage gaps".
- Companion: `integration-test-planner` takes the rows that need PostgreSQL, COM or the UI.

## Inputs
- The target: a class, function or file. Ask when missing.
- Whether to write the tests after the plan (default: plan only).

## Steps
1. Read `.agent/rules/test-conventions.md` and the layer rule for the target (`native-cpp-conventions`, `cppcli-bridge-conventions`, `csharp-winforms-conventions`).
2. Pick the test project from [Projects](#projects). Confirm that it mirrors the target folder. Report any mismatch.
3. Find existing tests in that project only: the mirror path first, then grep for the class and public member names.
4. Find the target's callers and callees with the `src/` graph: `graphify query` / `explain --graph <graph>` (`.agent/rules/graphify.md`). Use them only to derive rows (caller-imposed inputs, collaborators to fake). Without a graph, grep.
5. Build the coverage matrix: one row per behaviour that can fail on its own. Use [Row types](#row-types).
6. Mark each row `covered` (cite the test), `partial`, `indirect` (only reached through an integration or UI test), or `uncovered`.
7. Prune with [Prune rules](#prune-rules).
8. Report the plan in the output format.
9. When the user asks, write the tests. Run them with the `test-run` skill using tag `unit-managed` or `unit-native`. A new test must fail first when the code under test is not written yet.

## Projects
| Target | Test project | Framework |
| --- | --- | --- |
| `src/managed/Workshop.Core`, `Workshop.Contracts`, pure logic in `Workshop.UI` view models | `tests/managed/Workshop.Core.Tests` | NUnit 3, `[TestCase]` for parameters |
| `src/native/**` pure logic, posting rules, formatting | `tests/native/Workshop.Native.Tests` | `CppUnitTestFramework`, `TEST_CLASS`/`TEST_METHOD`, trait `Unit` |
| `src/bridge/**` marshaling and exception translation | `tests/native/Workshop.Native.Tests` (`/clr` test file) or `tests/managed/Workshop.Core.Tests` through the bridge API | per the file under test |

## Row types
| Row type | Source |
| --- | --- |
| Validation rule | Every guard: null, empty, range, length, format, state. One failing case per invalid condition, plus one valid boundary case. |
| Branch | Each `if`/`switch` arm, early return, and each term of a compound condition that can flip the result. |
| Boundary | Each comparison and limit: quantity 0, negative, maximum length, date edges. |
| Money and rounding | Each `decimal`/`Money` calculation: exact equality, rounding mode, currency scale. |
| Error path | Each thrown exception, failed `HRESULT`, or `Result` error code, and each handled dependency failure. |
| State change / output | Each mutation, returned value, or owned dependency call, including "the dependency is NOT called". |

## Prune rules
Drop or merge a row when:
- It tests a plain data holder, getter, setter, or an assigning constructor.
- It tests framework behaviour (MFC, WinForms, STL, Npgsql), SQL text, or private helpers directly.
- It tests test doubles, fixtures, or harness code.
- It hits the same branch as another row. Merge rows with the same assertion shape into one parameterized test.
- It needs PostgreSQL, COM registration, ODBC, or a window. Move it to `integration-test-planner`.

A test that cannot fail when the code is broken is extra. Behaviour that looks like a bug gets a flag and a question, not a test that pins it.

## Output format
Above the table: test project, test file (new or existing), and any convention mismatch.

| Test | Covers (row type + what) | Single / param (+ data) | Fakes |
| --- | --- | --- | --- |

Below the table:
- Proposed fakes or builders (kind and location), or none.
- Flags: unreachable, untestable as written, questionable behaviour.
- Counts: existing tests N / new tests N (M cases) / dropped rows N / moved to integration N.

## Done when
- Every row is covered, planned, dropped with a reason, or moved to integration.
- Every planned test name follows `Method_State_Expected`.

## Never
- Never compare money with a tolerance.
- Never add a test-only branch in production code. Use a fault point from WSA-07 or a seam inside owned paths.
- Never write tests before the user confirms the plan, unless the pipeline task says so.
