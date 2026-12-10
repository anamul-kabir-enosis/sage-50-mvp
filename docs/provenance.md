# Provenance

Every source file group of the repository and where it comes from. Constitution VII requires that everything is written for this repository and that every third-party package is recorded here.

**Status**: skeleton. Each ticket adds the rows for the file groups it creates. WSA-20 finalises this file.

Origin is one of: `written for this repo`, `generated`, `third-party package`. No repository license file exists yet; `Repository license` means the license that WSA-20 records for the repository. A file group written for this repository that needs a third-party tool at run time names that tool, its license and whether it is vendored in the *License* column.

| Source file group | Origin | License | Ticket |
| --- | --- | --- | --- |
| `CLAUDE.md`, `AGENTS.md`, `README.md` | written for this repo | Repository license | WSA-01 |
| `docs/spec/workshop-accounting-mvp-specification.md` | written for this repo | Repository license (MVP specification v2.1, frozen) | WSA-01 |
| `docs/agentic-workflow.md`, `docs/provenance.md`, `docs/spec/README.md`, `docs/decisions/**`, `docs/traceability/**`, `docs/evidence/README.md` | written for this repo | Repository license | WSA-01 |
| `docs/evidence/WSA-01/**` | generated | Repository license (output of the WSA-01 checks and test runs) | WSA-01 |
| `.github/ISSUE_TEMPLATE/**`, `.github/pull_request_template.md` | written for this repo | Repository license | WSA-01 |
| `.gitignore` base block (the `## …` header, lines 1–8, and the rules from `# Build results` to `# NUnit`; pre-existing before WSA-01) | third-party package | CC0-1.0. Derived from the github/gitignore `Dotnet.gitignore` and `VisualStudio.gitignore` templates; not a commercial accounting source | WSA-01 (recorded) |
| `.gitignore` `# Visual Studio / C++` block and `# Agentic workflow` block (with the `!docs/evidence/**` rule) | written for this repo | Repository license | WSA-01 |
| `.gitattributes`, `.editorconfig` | written for this repo | Repository license | WSA-01 |
| `tools/ready-tickets.ps1` | written for this repo | Repository license. Requires the GitHub `gh` CLI (third-party, MIT), not vendored | WSA-01 |
| `tools/tests/**` | written for this repo | Repository license. Depends on Pester >= 5 (third-party PowerShell module, Apache-2.0), not vendored | WSA-01 |
