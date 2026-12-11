# ADR-0002: No hosted CI for WSA-02

## Status

Accepted (operator decision)

## Decision

No hosted CI for WSA-02. The build is verified on the developer machine with `build/build.ps1` and `build/tests/Invoke-BuildTests.ps1`. A runner decision is deferred.

## Consequences

`build/required-components.json` stays the single list of required Visual Studio components, checked locally by `build/build.ps1`. A later ticket that adds CI records its runner choice in a new ADR.

## Ticket

WSA-02 (issue #3).
