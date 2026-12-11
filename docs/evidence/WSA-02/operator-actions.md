# WSA-02 operator actions

| Date | Decision | Effect | Used by |
| --- | --- | --- | --- |
| 2026-12-11 | Context-pack decision `owned_paths`: the operator extended the ticket's owned paths to `src/**`, `tests/**`, `docs/decisions/ADR-0002-ci-runner.md`, `docs/testing.md` and `CLAUDE.md` (see `workflow.json` -> `owned_paths`). | WSA-02 may edit the product skeleton, its tests, the CI runner ADR, the testing guide and `CLAUDE.md`. | T055 adds one rule line to `CLAUDE.md` (FR-021): a ticket may add source files to a project it owns; a new project or a project reference needs a `contract-change` issue. |
| 2026-12-11 | T001 (opening `contract-change` issues for the extra paths) is waived by the operator. No `contract-change` issue was opened. | The extension is recorded here and in the commit message instead of in an issue. | T055, T056 |
| 2026-12-11 | The CI run URL does not exist: T043 (first push and CI run) is pending and nothing has been pushed. | US4 CI evidence stays pending; no URL is recorded. | T057, T058, T059 |
