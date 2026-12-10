# File Ownership

Parallel features stay conflict-free only when each feature edits only its own files.

## Source of truth
- The ticket's GitHub issue lists **Owns** paths in its *File ownership* section.
- Intake copies them into `FEATURE_DIR/workflow.json` → `owned_paths` (globs relative to the repo root).
- Every feature also owns `docs/evidence/WSA-<nn>/**` and `docs/traceability/WSA-<nn>.md`.

## Rules
- Edit only paths that match `owned_paths`.
- Read any path. Reading does not need ownership.
- Before each commit and at `release.tech_lead_review`, run `.agent/workflow/scripts/Test-OwnedPaths.ps1 -FeatureDir <FEATURE_DIR>`. A violation blocks the commit.
- To change a file outside `owned_paths`:
  1. Stop the edit.
  2. Open a `contract-change` issue that names the owning ticket, the file, and the needed change.
  3. Continue behind a local adapter or stub inside owned paths, or return `blocked`.
- Never add a project to `Workshop.sln`, a project reference, or an ID range. Those belong to WSA-02 and need a `contract-change` issue.
- Shared append-only files (for example a CI job block) may be edited only in the block that the ticket names.
