# WSA-05 single-source Npgsql pin (T078; US7-AC3)

**Date**: 2026-12-13 | **MSBuild**: 17.14 | **Method**: evaluation only

**Full rebuild: Deferred by the operator on 2026-12-13, owner: operator.**

**The full rebuild with another Npgsql version was not run.** Only Npgsql 8.0.9 is in the local NuGet cache, so a rebuild needs a download that the operator has not approved. The clause "the built output carries the new version" of US7-AC3 is therefore not proved.

## What was run

`src/managed/Workshop.Data/Workshop.Data.csproj`, evaluated twice, with no restore and no target:

```text
MSBuild.exe src/managed/Workshop.Data/Workshop.Data.csproj -p:Configuration=Debug -p:Platform=x86
    -getProperty:NpgsqlVersion -getItem:PackageReference -getItem:PackagePin [-p:NpgsqlVersion=8.0.7]
```

| Evaluated value | No override | `NpgsqlVersion=8.0.7` |
| --- | --- | --- |
| Property `NpgsqlVersion` | 8.0.9 | 8.0.7 |
| `PackageReference` Npgsql, `Version` | 8.0.9 | 8.0.7 |
| `PackagePin` Npgsql, `Version` | 8.0.9 | 8.0.7 |
| `PackagePin` Npgsql, `AssemblyVersion` | 8.0.9.0 | 8.0.7.0 |
| The 15 other `PackagePin` items | unchanged | unchanged |

After both evaluations the 9 `project.assets.json` files and the tracked files were unchanged.

The static single-source check `PinSource_NpgsqlVersionChanged_OnlyVersionsPropsNeedsEditing` (`tests/Fixtures/setup/Dependencies.Tests.ps1`) ran in the final verify (`final-verify.log`): the version literal is written once, in `build/versions.props`, and no other build input carries it.

## Limits of this proof

- A `-p:` global property overrides every assignment, so the evaluation shows that the consumers follow the property, not that editing the file is enough. The static check covers the second part.
- A real version change also regenerates the `packages.lock.json` files. If the new Npgsql version brings other transitive versions, the 15 `PackagePin` items in `build/versions.props` must change too; `Expected_PinItems_MatchLockFileResolvedVersions` fails until they do.
- `docs/dependencies.md` and `docs/provenance.md` record the version and are updated by hand.
