# ADR-0002: CI runner and toolset components

## Status

Proposed

## Context

The build needs the v142 toolset, MFC and C++/CLI for v142, Windows SDK 10.0.22621 and the test tools (`build/required-components.json`). A GitHub-hosted Windows image may lack some of them (WSA-02, FR-015, FR-016).

## Decision

Skeleton. Run `.github/workflows/build.yml` on the pinned `windows-2022` image, check every component of `build/required-components.json` with `vswhere`, and install a missing one with the Visual Studio installer before the build. The result of the component check in the first green run is recorded here when that run exists. If a component cannot be installed on the hosted image, a self-hosted runner is required and this record says so.

## Runner choice

`windows-2022` (pinned, not `windows-latest`), because it ships Visual Studio 2022 with the v142 toolset available as an optional component and the Windows 11 SDK. Both configurations (Debug, Release) run as a matrix on every pull request, with `RestoreLockedMode=true`.

## Installer decision

The workflow reads `build/required-components.json`, checks each component with `vswhere` and, for a missing one, runs `vs_installer.exe modify --add <id> --quiet --norestart` before the build. It then re-checks and fails with exit code 2 naming any component that is still missing.

## Component check result

pending first run

## Self-hosted runner

If the installer cannot add a component on the hosted image (a failed re-check in the first run), this decision changes to require a self-hosted Windows runner that has the components of `build/required-components.json` preinstalled, and `runs-on` in `.github/workflows/build.yml` changes to its label.

## Consequences

The component list has one source, `build/required-components.json`. A later ticket that needs another component edits that file only.

## Ticket

WSA-02 (issue #3).
