# Hosted CI dropped

The operator decided that WSA-02 ships no hosted CI. `.github/workflows/build.yml` and its Pester tests were removed. US4-AC1 and US4-AC3 are dropped; the local build (`build/build.ps1`, `build/tests/Invoke-BuildTests.ps1`) is the verification. Earlier evidence logs that mention the workflow tests are kept unchanged as history. See `docs/decisions/ADR-0002-ci-runner.md`.
