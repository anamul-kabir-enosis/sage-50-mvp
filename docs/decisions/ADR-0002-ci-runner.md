# ADR-0002: CI runner and toolset components

## Status

Proposed

## Context

The build needs the v142 toolset, MFC and C++/CLI for v142, Windows SDK 10.0.22621 and the test tools (`build/required-components.json`). A GitHub-hosted Windows image may lack some of them (WSA-02, FR-015, FR-016).

## Decision

Skeleton. Run `.github/workflows/build.yml` on the pinned `windows-2022` image, check every component of `build/required-components.json` with `vswhere`, and install a missing one with the Visual Studio installer before the build. The result of the component check in the first green run is recorded here when that run exists. If a component cannot be installed on the hosted image, a self-hosted runner is required and this record says so.

## Consequences

The component list has one source, `build/required-components.json`. A later ticket that needs another component edits that file only.

## Ticket

WSA-02 (issue #3).
