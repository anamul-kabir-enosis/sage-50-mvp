# WSA-05 baseline (T001)

- Branch `wsa-05-postgresql-18-dev-environment` at commit `fc0868f` (contract-changes CC-1 #30, CC-2 #31, CC-3 #32 merged).
- Npgsql 8.0.9: `build/versions.props` `NpgsqlVersion`, referenced from `src/managed/Workshop.Data/Workshop.Data.csproj`.
- Native tests: `tests/native/Workshop.Native.Tests/Workshop.Native.Tests.vcxproj` links `Workshop.NativeData.lib` and references the `Workshop.NativeData` project.
- Provenance: `docs/provenance.md` rows for Npgsql, its transitive set, psqlODBC and the PostgreSQL 18 installer are present (#32).
- `.github/workflows/` does not exist (see `ci-dropped.md`).
- `Test-OwnedPaths.ps1 -FeatureDir <FEATURE_DIR>`: `ok: true`, 0 files checked, 0 violations.
