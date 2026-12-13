Describe 'Secrets' {
    BeforeAll {
        $repo = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
        $setup = Join-Path $repo 'tools\dev-setup.ps1'
        . $setup
        Import-DotEnv -Path (Join-Path $repo '.env')
        # Built from parts so that this tracked file does not hold the text it searches for.
        $sentinel = 'Sentinel-' + 'Pw-1'
        $psql = Find-Psql -Major '18'
        $adminRole = if ($env:WSA_PG_ADMIN_ROLE) { $env:WSA_PG_ADMIN_ROLE } else { 'postgres' }
        $pgHost = if ($env:WSA_PG_HOST) { $env:WSA_PG_HOST } else { 'localhost' }
        $pgPort = if ($env:WSA_PG_PORT) { [int]$env:WSA_PG_PORT } else { 5432 }
        $names = @('WSA_APP_PASSWORD', 'WSA_PROVISIONER_PASSWORD', 'WSA_PG_ADMIN_PASSWORD', 'WSA_PG_ADMIN_ROLE')
        $savedEnv = @{}
        foreach ($n in $names) { $savedEnv[$n] = [Environment]::GetEnvironmentVariable($n) }

        # Throw-away roles and a temporary config only: the sentinel never reaches a real role or the user's config.
        $id = [guid]::NewGuid().ToString('N').Substring(0, 8)
        $app = "wsa_test_wsa05_a_$id"
        $prov = "wsa_test_wsa05_p_$id"
        $dir = Join-Path ([IO.Path]::GetTempPath()) "wsa05-secrets-$id"
        New-Item -ItemType Directory -Path $dir | Out-Null
        $config = Join-Path $dir 'config.json'
        # Stands in for Initialize-ProofDb.ps1 and prints the passwords, as a leaking error message would.
        $proofStub = Join-Path $dir 'proof-stub.ps1'
        Set-Content -LiteralPath $proofStub -Value 'Write-Host "proof $env:WSA_APP_PASSWORD $env:WSA_PROVISIONER_PASSWORD"; exit 0'

        function Invoke-Setup {
            param([string]$LogPath)
            $out = & pwsh -NoProfile -File $setup -ConfigPath $config -AppRole $app -ProvisionerRole $prov -LogPath $LogPath -ProofScript $proofStub 2>&1 | Out-String
            [pscustomobject]@{ Exit = $LASTEXITCODE; Output = $out }
        }

        # Runs Invoke-SelfTest.ps1 in a copy of the repository with a stub build and a stub vstest that prints the
        # passwords, as a leaking error message would. No server login happens.
        function Invoke-StubbedSelfTest {
            $stub = Join-Path $dir 'repo'
            New-Item -ItemType Directory -Path "$stub\tools", "$stub\build", "$stub\db\proof" -Force | Out-Null
            Copy-Item -LiteralPath $setup -Destination "$stub\tools\dev-setup.ps1"
            Copy-Item -LiteralPath (Join-Path $repo 'db\proof\Invoke-SelfTest.ps1') -Destination "$stub\db\proof\Invoke-SelfTest.ps1"
            $vstest = Join-Path $stub 'fake-vstest.ps1'
            Set-Content -LiteralPath $vstest -Value @(
                'Write-Output "Npgsql failure: Password=$env:WSA_APP_PASSWORD"'
                'Write-Output "provisioner $env:WSA_PROVISIONER_PASSWORD admin $env:WSA_PG_ADMIN_PASSWORD"'
                "Write-Output '  MATCH'"
                'exit 0')
            Set-Content -LiteralPath "$stub\build\BuildCommon.ps1" -Value "function Find-VsToolingPath { [pscustomobject]@{ VsTest = '$($vstest.Replace("'", "''"))' } }"
            Set-Content -LiteralPath "$stub\build\build.ps1" -Value 'exit 0'
            $evidence = Join-Path $stub 'selftest-output.txt'
            $out = & pwsh -NoProfile -File "$stub\db\proof\Invoke-SelfTest.ps1" -OutputPath $evidence 2>&1 | Out-String
            [pscustomobject]@{ Exit = $LASTEXITCODE; Output = $out; Evidence = [IO.File]::ReadAllText($evidence) }
        }
    }

    AfterAll {
        foreach ($n in $names) { [Environment]::SetEnvironmentVariable($n, $savedEnv[$n]) }
        foreach ($r in @($app, $prov)) {
            if ($r -match '^wsa_test_wsa05_[ap]_[0-9a-f]{8}$') {
                Invoke-Psql -Psql $psql -PgHost $pgHost -Port $pgPort -Role $adminRole -Password $env:WSA_PG_ADMIN_PASSWORD -Sql "DROP ROLE IF EXISTS `"$r`";" | Out-Null
            }
        }
        if ($dir) { Remove-Item -LiteralPath $dir -Recurse -Force -ErrorAction SilentlyContinue }
    }

    It 'FullRun_SentinelPassword_AppearsInNoConfigLogEvidenceOrTrackedFile' -Tag 'US6-AC1' {
        $env:WSA_APP_PASSWORD = $sentinel
        $env:WSA_PROVISIONER_PASSWORD = $sentinel

        $setupLog = Join-Path $dir 'setup.log'
        $run = Invoke-Setup $setupLog
        $run.Exit | Should -Be 0
        # Both roles accept the sentinel, so the run above really used it.
        foreach ($r in @($app, $prov)) {
            (Invoke-Psql -Psql $psql -PgHost $pgHost -Port $pgPort -Role $r -Password $sentinel -Sql 'select 1;').Out | Should -Be '1'
        }

        # An error path whose message would carry the password must reach the output redacted.
        $env:WSA_PG_ADMIN_ROLE = $sentinel
        $errorLog = Join-Path $dir 'setup-error.log'
        $failed = Invoke-Setup $errorLog
        $env:WSA_PG_ADMIN_ROLE = $savedEnv['WSA_PG_ADMIN_ROLE']
        $failed.Exit | Should -Be 1
        $failed.Output | Should -Match "Role name '\*\*\*'"

        $env:WSA_PG_ADMIN_PASSWORD = $sentinel
        $selfTest = Invoke-StubbedSelfTest
        $env:WSA_PG_ADMIN_PASSWORD = $savedEnv['WSA_PG_ADMIN_PASSWORD']
        $selfTest.Exit | Should -Be 0

        $captured = [ordered]@{
            'config file'         = [IO.File]::ReadAllText($config)
            'setup output'        = $run.Output
            'setup log'           = [IO.File]::ReadAllText($setupLog)
            'setup error output'  = $failed.Output
            'setup error log'     = [IO.File]::ReadAllText($errorLog)
            'self-test output'    = $selfTest.Output
            'self-test evidence'  = $selfTest.Evidence
        }
        $run.Output | Should -Match 'proof \*\*\* \*\*\*'
        foreach ($name in $captured.Keys) {
            $captured[$name].Contains($sentinel) | Should -BeFalse -Because "RED: the $name must not hold the password"
        }
        $selfTest.Evidence | Should -Match 'Password=\*\*\*'

        $tracked = @(git -C $repo -c core.quotepath=off ls-files --cached --others --exclude-standard)
        $tracked.Count | Should -BeGreaterThan 0
        $files = @($tracked | ForEach-Object { Join-Path $repo $_ }) +
            @(Get-ChildItem -LiteralPath (Join-Path $repo 'docs\evidence') -Recurse -File | ForEach-Object FullName)
        $hits = @($files | Where-Object { (Test-Path -LiteralPath $_ -PathType Leaf) -and [IO.File]::ReadAllText($_).Contains($sentinel) })
        $hits | Should -BeNullOrEmpty
    }
}
