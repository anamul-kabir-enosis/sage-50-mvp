# WSA-02 US2 verify

| Step | Command | Result |
| --- | --- | --- |
| RED | `pwsh -File build/tests/Invoke-BuildTests.ps1 -Tag US2` | 5 failed on assertions (us2-red.txt): US2-AC1..AC5, no build or parameter errors |
| Fast | `pwsh -File build/tests/Invoke-BuildTests.ps1 -SkipSlow -Tag US1,US2,Guard` | 7 passed, 0 failed (us2-fast.txt) |
| Full | `pwsh -File build/tests/Invoke-BuildTests.ps1 -Tag US1,US2,Guard` (with Slow) | 19 passed, 0 failed (us2-full.txt) |
| Outputs | `pwsh -File build/Test-BuildOutputs.ps1 -Configuration Release` | exit 0; listing in us2-outputs-release.txt |

Local run, no CI; T001/T002 waived by the operator.
