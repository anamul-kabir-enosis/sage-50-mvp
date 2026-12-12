Describe 'DevSetup' {
    BeforeAll {
        $repo = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
        $setup = Join-Path $repo 'tools\dev-setup.ps1'
        . $setup
        Import-DotEnv -Path (Join-Path $repo '.env')
        $psql = Find-Psql -Major '18'
        $adminRole = if ($env:WSA_PG_ADMIN_ROLE) { $env:WSA_PG_ADMIN_ROLE } else { 'postgres' }
        $pgHost = if ($env:WSA_PG_HOST) { $env:WSA_PG_HOST } else { 'localhost' }
        $pgPort = if ($env:WSA_PG_PORT) { [int]$env:WSA_PG_PORT } else { 5432 }
        $created = New-Object System.Collections.Generic.List[string]
        $proofDatabases = New-Object System.Collections.Generic.List[string]
        $tempDirs = New-Object System.Collections.Generic.List[string]
        $hives = New-Object System.Collections.Generic.List[string]
        $names = @('WSA_APP_PASSWORD', 'WSA_PROVISIONER_PASSWORD', 'WSA_PG_ADMIN_PASSWORD', 'WSA_PG_PORT', 'WSA_PG_HOST', 'WSA_CATALOG_DB')
        $savedEnv = @{}
        foreach ($n in $names) { $savedEnv[$n] = [Environment]::GetEnvironmentVariable($n) }

        function New-Case {
            $id = [guid]::NewGuid().ToString('N').Substring(0, 8)
            $dir = Join-Path ([IO.Path]::GetTempPath()) "wsa05-setup-$id"
            New-Item -ItemType Directory -Path $dir | Out-Null
            $tempDirs.Add($dir)
            $app = "wsa_test_wsa05_a_$id"
            $prov = "wsa_test_wsa05_p_$id"
            $created.Add($app); $created.Add($prov)
            # Stands in for Initialize-ProofDb.ps1: records how it was called and touches no database.
            $proofStub = Join-Path $dir 'proof-stub.ps1'
            Set-Content -LiteralPath $proofStub -Value @'
param([string]$ProvisionerRole, [string]$AppRole)
Add-Content -LiteralPath (Join-Path $PSScriptRoot 'proof-calls.txt') -Value "$ProvisionerRole|$AppRole|$($args.Count)"
Write-Host 'WSA-PROOF-OK: stub'
exit 0
'@
            [pscustomobject]@{
                Dir = $dir; App = $app; Prov = $prov
                ProofStub = $proofStub
                Config = Join-Path $dir 'config.json'
                AppPw = [guid]::NewGuid().ToString('N'); ProvPw = [guid]::NewGuid().ToString('N')
            }
        }

        function New-FakeOdbcRoot {
            param([switch]$Only64Bit)
            $root = "HKCU:\Software\WsaTest05\$([guid]::NewGuid().ToString('N'))"
            New-Item -Path "$root\ODBC Drivers" -Force | Out-Null
            $hives.Add($root)
            $dll = Join-Path ([IO.Path]::GetTempPath()) "wsa05-fake-driver-$([guid]::NewGuid().ToString('N')).dll"
            Set-Content -LiteralPath $dll -Value 'fake'
            $tempDirs.Add($dll)
            $name = if ($Only64Bit) { 'PostgreSQL Unicode(x64)' } else { 'PostgreSQL Unicode(x86)' }
            New-ItemProperty -Path "$root\ODBC Drivers" -Name $name -Value 'Installed' | Out-Null
            New-Item -Path "$root\$name" -Force | Out-Null
            New-ItemProperty -Path "$root\$name" -Name 'Driver' -Value $dll | Out-Null
            $root
        }

        function Invoke-Admin {
            param([string]$Sql)
            Invoke-Psql -Psql $psql -PgHost $pgHost -Port $pgPort -Role $adminRole -Password $env:WSA_PG_ADMIN_PASSWORD -Sql $Sql
        }

        function Get-RoleState {
            param([string]$Role)
            (Invoke-Admin "select oid || ',' || rolcanlogin::int || ',' || rolcreatedb::int from pg_roles where rolname = '$Role';").Out
        }

        # Independent of the script's own encoding: libpq reads a password file as raw bytes, written here as UTF-8.
        function Test-RoleLogin {
            param([string]$Role, [string]$Password, [string]$Dir)
            $file = Join-Path $Dir 'pgpass'
            $escaped = $Password.Replace('\', '\\').Replace(':', '\:')
            [IO.File]::WriteAllText($file, "*:*:*:${Role}:$escaped`n", (New-Object Text.UTF8Encoding($false)))
            $savedFile = $env:PGPASSFILE
            $savedPassword = $env:PGPASSWORD
            try {
                $env:PGPASSFILE = $file
                $env:PGPASSWORD = $null
                & $psql -X -w -h $pgHost -p $pgPort -U $Role -d postgres -t -A -c 'select 1' 2>&1 | Out-Null
                $LASTEXITCODE -eq 0
            } finally {
                $env:PGPASSFILE = $savedFile
                $env:PGPASSWORD = $savedPassword
                Remove-Item -LiteralPath $file -Force
            }
        }

        function Invoke-Setup {
            param($Case, [string]$OdbcRoot, [hashtable]$Env = @{}, [string]$ScriptPath = $setup, [string]$ConfigPath = $Case.Config, [string]$ProofScript = $Case.ProofStub)
            $env:WSA_APP_PASSWORD = $Case.AppPw
            $env:WSA_PROVISIONER_PASSWORD = $Case.ProvPw
            foreach ($k in $Env.Keys) { [Environment]::SetEnvironmentVariable($k, $Env[$k]) }
            try {
                $out = & pwsh -NoProfile -File $ScriptPath -ConfigPath $ConfigPath -AppRole $Case.App -ProvisionerRole $Case.Prov `
                    -OdbcRoot $OdbcRoot -DriverVersionOverride '18.00.0009' -ProofScript $ProofScript 2>&1 | Out-String
                [pscustomobject]@{ Exit = $LASTEXITCODE; Output = $out }
            } finally {
                foreach ($n in $names) { [Environment]::SetEnvironmentVariable($n, $savedEnv[$n]) }
            }
        }
    }

    AfterAll {
        # Only the throw-away proof databases of this run; they go before the roles that own them.
        foreach ($d in $proofDatabases) {
            if ($d -match '^wsa_proof_t[0-9a-f]{8}$') { Invoke-Admin "DROP DATABASE IF EXISTS `"$d`";" | Out-Null }
        }
        foreach ($r in $created) {
            if ($r -match '^wsa_test_wsa05_[ap]_[0-9a-f]{8}$') { Invoke-Admin "DROP ROLE IF EXISTS `"$r`";" | Out-Null }
        }
        foreach ($h in $hives) { Remove-Item -LiteralPath $h -Recurse -Force -ErrorAction SilentlyContinue }
        foreach ($d in $tempDirs) { Remove-Item -LiteralPath $d -Recurse -Force -ErrorAction SilentlyContinue }
        foreach ($n in $names) { [Environment]::SetEnvironmentVariable($n, $savedEnv[$n]) }
    }

    It 'Setup_CleanMachineState_ReadiesServerDriverAndRoles' -Tag 'US1-AC1' {
        $c = New-Case
        $r = Invoke-Setup $c (New-FakeOdbcRoot)
        $r.Exit | Should -Be 0
        $r.Output | Should -Match 'WSA-SETUP-OK: PostgreSQL 18'
        $r.Output | Should -Match "driver 'PostgreSQL Unicode\(x86\)'"
        $r.Output | Should -Match "role '$($c.App)': created"
        $r.Output | Should -Match "role '$($c.Prov)': created"
        (Get-RoleState $c.App) | Should -Match ',1,1$'
        (Get-RoleState $c.Prov) | Should -Match ',1,1$'
    }

    It 'Setup_Completed_WritesConfigWithoutPasswords' -Tag 'US1-AC2' {
        $c = New-Case
        $r = Invoke-Setup $c (New-FakeOdbcRoot)
        $r.Exit | Should -Be 0
        $text = [IO.File]::ReadAllText($c.Config)
        $cfg = $text | ConvertFrom-Json
        $cfg.host | Should -Be 'localhost'
        $cfg.port | Should -Be 5432
        $cfg.appRole | Should -Be $c.App
        $cfg.provisioningRole | Should -Be $c.Prov
        $cfg.catalogDatabase | Should -Not -BeNullOrEmpty
        $text | Should -Not -Match '(?i)password'
        $text.Contains($c.AppPw) | Should -BeFalse
        $text.Contains($c.ProvPw) | Should -BeFalse
        $r.Output.Contains($c.AppPw) | Should -BeFalse
        $r.Output.Contains($c.ProvPw) | Should -BeFalse
    }

    It 'Setup_RunTwice_ChangesNothingAndReportsPresent' -Tag 'US1-AC3' {
        $c = New-Case
        $hive = New-FakeOdbcRoot
        (Invoke-Setup $c $hive).Exit | Should -Be 0
        $before = @{ App = Get-RoleState $c.App; Prov = Get-RoleState $c.Prov; Written = (Get-Item $c.Config).LastWriteTimeUtc; Text = [IO.File]::ReadAllText($c.Config) }
        $r = Invoke-Setup $c $hive
        $r.Exit | Should -Be 0
        $r.Output | Should -Not -Match 'created|repaired'
        $r.Output | Should -Match "role '$($c.App)': already present"
        $r.Output | Should -Match "role '$($c.Prov)': already present"
        $r.Output | Should -Match 'config .*: already present'
        (Get-RoleState $c.App) | Should -Be $before.App
        (Get-RoleState $c.Prov) | Should -Be $before.Prov
        (Get-Item $c.Config).LastWriteTimeUtc | Should -Be $before.Written
        [IO.File]::ReadAllText($c.Config) | Should -BeExactly $before.Text
    }

    It 'Setup_NoPasswordSupplied_StopsNamingVariableAndCreatesNoRole' -Tag 'US1-AC4' {
        $c = New-Case
        $tmp = Join-Path $c.Dir 'repo'
        New-Item -ItemType Directory -Path "$tmp\tools", "$tmp\build" | Out-Null
        Copy-Item $setup "$tmp\tools\dev-setup.ps1"
        Copy-Item (Join-Path $repo 'build\versions.props') "$tmp\build\versions.props"
        $r = Invoke-Setup $c (New-FakeOdbcRoot) -ScriptPath "$tmp\tools\dev-setup.ps1" -Env @{ WSA_APP_PASSWORD = ''; WSA_PROVISIONER_PASSWORD = ''; WSA_PG_ADMIN_PASSWORD = '' }
        $r.Exit | Should -Be 10
        $r.Output | Should -Match 'WSA-SETUP-10'
        $r.Output | Should -Match 'WSA_APP_PASSWORD'
        $r.Output | Should -Match 'WSA_PROVISIONER_PASSWORD'
        $r.Output | Should -Match '\.env\.example'
        Get-RoleState $c.App | Should -BeNullOrEmpty
        Get-RoleState $c.Prov | Should -BeNullOrEmpty
        Test-Path $c.Config | Should -BeFalse
    }

    It 'Setup_NoAdminPassword_StopsNamingWsaPgAdminPasswordAndCreatesNoRole' -Tag 'US1-AC4' {
        $c = New-Case
        $tmp = Join-Path $c.Dir 'repo'
        New-Item -ItemType Directory -Path "$tmp\tools", "$tmp\build" | Out-Null
        Copy-Item $setup "$tmp\tools\dev-setup.ps1"
        Copy-Item (Join-Path $repo 'build\versions.props') "$tmp\build\versions.props"
        $r = Invoke-Setup $c (New-FakeOdbcRoot) -ScriptPath "$tmp\tools\dev-setup.ps1" -Env @{ WSA_PG_ADMIN_PASSWORD = '' }
        $r.Exit | Should -Be 10
        $r.Output | Should -Match 'WSA_PG_ADMIN_PASSWORD'
        $r.Output | Should -Not -Match 'WSA_APP_PASSWORD'
        $r.Output | Should -Match '\.env\.example'
        Get-RoleState $c.App | Should -BeNullOrEmpty
    }

    # Port 1 is closed, so this run cannot create a role with the published value even if the check regresses.
    It 'Setup_PlaceholderPassword_StopsNamingVariableAsMissing' -Tag 'US1-AC4' {
        $c = New-Case
        $r = Invoke-Setup $c (New-FakeOdbcRoot) -Env @{ WSA_APP_PASSWORD = 'change-me'; WSA_PG_PORT = '1' }
        $r.Exit | Should -Be 10 -Because 'RED: the .env.example placeholder is not a password'
        $r.Output | Should -Match 'WSA-SETUP-10'
        $r.Output | Should -Match 'WSA_APP_PASSWORD'
        $r.Output | Should -Not -Match 'WSA_PROVISIONER_PASSWORD'
        $r.Output | Should -Match 'No role was created'
        Get-RoleState $c.App | Should -BeNullOrEmpty
    }

    It 'Setup_RoleNameWithUpperCase_IsRefused' -Tag 'US1-AC4' {
        $c = New-Case
        $c.App = $c.App.ToUpperInvariant()
        $r = Invoke-Setup $c (New-FakeOdbcRoot) -Env @{ WSA_PG_PORT = '1' }
        $r.Exit | Should -Be 1 -Because 'RED: the message asks for a lowercase identifier'
        $r.Output | Should -Match 'not a lowercase identifier'
    }

    It 'Setup_NonAsciiPassword_CreatesRoleThatLogsInAndRunsAgain' -Tag 'US1-AC1' {
        $c = New-Case
        $c.AppPw += [string]::new([char[]](0xE9, 0xDF, 0x20AC, 0xC1, 0x44F, 0xDD))
        $hive = New-FakeOdbcRoot
        $r = Invoke-Setup $c $hive
        $r.Exit | Should -Be 0 -Because 'RED: the SQL must reach psql as UTF-8'
        Test-RoleLogin $c.App $c.AppPw $c.Dir | Should -BeTrue -Because 'the app drivers send the password as UTF-8'
        $again = Invoke-Setup $c $hive
        $again.Exit | Should -Be 0 -Because 'RED: the login check must send the same bytes'
        $again.Output | Should -Match "role '$($c.App)': already present"
        $r.Output.Contains($c.AppPw) | Should -BeFalse
        $again.Output.Contains($c.AppPw) | Should -BeFalse
    }

    It 'Setup_ExistingRoleWithOtherPassword_StopsWithoutChangingTheRole' -Tag 'US1-AC3' {
        $c = New-Case
        $hive = New-FakeOdbcRoot
        (Invoke-Setup $c $hive).Exit | Should -Be 0
        $before = Get-RoleState $c.App
        $original = $c.AppPw
        Remove-Item -LiteralPath $c.Config
        $c.AppPw = [guid]::NewGuid().ToString('N')
        $r = Invoke-Setup $c $hive
        $r.Exit | Should -Be 1 -Because 'RED: a role that cannot log in is not ready'
        $r.Output | Should -Match "role '$($c.App)' exists but cannot log in"
        $r.Output | Should -Match 'WSA_APP_PASSWORD'
        $r.Output | Should -Not -Match "role '$($c.App)': already present|setup complete"
        $r.Output.Contains($c.AppPw) | Should -BeFalse
        Test-Path $c.Config | Should -BeFalse
        Get-RoleState $c.App | Should -Be $before
        Test-RoleLogin $c.App $original $c.Dir | Should -BeTrue
        Test-RoleLogin $c.App $c.AppPw $c.Dir | Should -BeFalse
    }

    # The fake registry root does not exist, so even without the version check this run stops before the server.
    It 'Setup_WindowsPowerShell_StopsNamingRequiredVersion' -Tag 'US1-AC1' {
        $c = New-Case
        $absent = "HKCU:\Software\WsaTest05\absent-$([guid]::NewGuid().ToString('N'))"
        $out = & powershell.exe -NoProfile -File $setup -ConfigPath $c.Config -AppRole $c.App -ProvisionerRole $c.Prov -OdbcRoot $absent -ProofScript $c.ProofStub 2>&1 | Out-String
        $LASTEXITCODE | Should -Not -Be 0
        ($out -replace '\s+', '') | Should -Match '(?i)#requires.*7\.2' -Because 'RED: Windows PowerShell must be told which version is needed'
        Test-Path $c.Config | Should -BeFalse
    }

    It 'Setup_CatalogNameNotADatabaseName_StopsBeforeAnyRole' -Tag 'US4-AC2' {
        $c = New-Case
        $r = Invoke-Setup $c (New-FakeOdbcRoot) -Env @{ WSA_CATALOG_DB = 'wsa;x y'; WSA_PG_PORT = '1' }
        $r.Exit | Should -Be 1 -Because 'RED: the catalog name is written into config.json'
        $r.Output | Should -Match 'WSA_CATALOG_DB'
        Test-Path $c.Config | Should -BeFalse
        Get-RoleState $c.App | Should -BeNullOrEmpty
    }

    It 'Setup_HostWithSeparator_StopsBeforeAnyRole' -Tag 'US4-AC4' {
        $c = New-Case
        $r = Invoke-Setup $c (New-FakeOdbcRoot) -Env @{ WSA_PG_HOST = 'localhost;Database=other'; WSA_PG_PORT = '1' }
        $r.Exit | Should -Be 1 -Because 'RED: the host is written into config.json and a connection string'
        $r.Output | Should -Match 'WSA_PG_HOST'
        Test-Path $c.Config | Should -BeFalse
        Get-RoleState $c.App | Should -BeNullOrEmpty
    }

    It 'Setup_DefaultProofScript_IsTheRepositoryInitializer' -Tag 'US1-AC1' {
        $ProofScript | Should -Be (Join-Path $repo 'db\proof\Initialize-ProofDb.ps1')
        Test-Path -LiteralPath $ProofScript | Should -BeTrue
    }

    It 'Setup_RolesReady_RunsProofInitializerForThoseRolesAndDefaultDatabase' -Tag 'US1-AC1' {
        $c = New-Case
        $r = Invoke-Setup $c (New-FakeOdbcRoot)
        $r.Exit | Should -Be 0
        # No third argument: the initializer keeps its default database name.
        @(Get-Content -LiteralPath (Join-Path $c.Dir 'proof-calls.txt') -ErrorAction SilentlyContinue) |
            Should -Be @("$($c.Prov)|$($c.App)|0") -Because 'RED: setup must ready the proof database'
        $r.Output | Should -Match 'WSA-SETUP-OK: proof database: ready'
    }

    It 'Setup_ProofInitializerFails_ExitsNonZeroRedactedWithoutConfig' -Tag 'US1-AC1' {
        $c = New-Case
        $failing = Join-Path $c.Dir 'proof-fails.ps1'
        Set-Content -LiteralPath $failing -Value 'Write-Host "WSA-PROOF-1: boom $env:WSA_PROVISIONER_PASSWORD"; exit 1'
        $log = Join-Path $c.Dir 'setup.log'
        $out = & {
            $env:WSA_APP_PASSWORD = $c.AppPw
            $env:WSA_PROVISIONER_PASSWORD = $c.ProvPw
            try {
                & pwsh -NoProfile -File $setup -ConfigPath $c.Config -AppRole $c.App -ProvisionerRole $c.Prov -OdbcRoot (New-FakeOdbcRoot) `
                    -DriverVersionOverride '18.00.0009' -ProofScript $failing -LogPath $log 2>&1 | Out-String
                "exit=$LASTEXITCODE"
            } finally {
                foreach ($n in $names) { [Environment]::SetEnvironmentVariable($n, $savedEnv[$n]) }
            }
        }
        $out[-1] | Should -Be 'exit=1' -Because 'RED: a failed proof database step must fail setup'
        $out[0] | Should -Match 'WSA-SETUP-1: the proof database step failed'
        $out[0] | Should -Match 'WSA-PROOF-1: boom \*\*\*'
        $out[0] | Should -Not -Match 'setup complete'
        $out[0].Contains($c.ProvPw) | Should -BeFalse
        [IO.File]::ReadAllText($log).Contains($c.ProvPw) | Should -BeFalse
        Test-Path $c.Config | Should -BeFalse
    }

    # The real initializer, pointed at a throw-away wsa_proof_t<id> database; wsa_proof is never touched.
    It 'Setup_RunTwiceWithRealInitializer_LeavesProofDatabaseReadyAndReportsPresent' -Tag 'US1-AC3' {
        $c = New-Case
        $database = 'wsa_proof_t' + [guid]::NewGuid().ToString('N').Substring(0, 8)
        $proofDatabases.Add($database)
        $wrapper = Join-Path $c.Dir 'proof-throwaway.ps1'
        $initializer = Join-Path $repo 'db\proof\Initialize-ProofDb.ps1'
        Set-Content -LiteralPath $wrapper -Value @(
            'param([string]$ProvisionerRole, [string]$AppRole)'
            "& pwsh -NoProfile -NonInteractive -File '$initializer' -DatabaseName $database -ProvisionerRole `$ProvisionerRole -AppRole `$AppRole"
            'exit $LASTEXITCODE')
        $hive = New-FakeOdbcRoot
        $snapshot = "\connect $database`nselect (select datacl::text from pg_database where datname = current_database()) || " +
            "(select relacl::text from pg_class where oid = 'public.proof_row'::regclass) || " +
            "(select string_agg(id || '|' || label || '|' || amount || '|' || created, ';' order by id) from public.proof_row);"

        $first = Invoke-Setup $c $hive -ProofScript $wrapper
        $first.Exit | Should -Be 0
        $first.Output | Should -Match "database '$database': created"
        $before = (Invoke-Admin $snapshot).Out
        $before | Should -Match '1\|ALDER\|12\.50\|2026-01-01'
        (Invoke-Psql -Psql $psql -PgHost $pgHost -Port $pgPort -Role $c.App -Password $c.AppPw `
            -Sql "\connect $database`nselect label from public.proof_row where id = 1;").Out | Should -Be 'ALDER'

        $second = Invoke-Setup $c $hive -ProofScript $wrapper
        $second.Exit | Should -Be 0
        $second.Output | Should -Match "database '$database': already present"
        $second.Output | Should -Not -Match 'created|repaired'
        (Invoke-Admin $snapshot).Out | Should -Be $before
        $second.Output.Contains($c.ProvPw) | Should -BeFalse
    }

    # Occurrences are counted on the server; no line of the server log reaches this process.
    It 'Setup_FailedCreateRole_KeepsPasswordOutOfServerLog' -Tag 'US6-AC1' {
        $c = New-Case
        if ((Invoke-Admin "select pg_current_logfile() is not null;").Out -ne 't') {
            Set-ItResult -Skipped -Because 'the server writes no log file (logging_collector is off)'
            return
        }
        $sql = Get-CreateRoleSql -Role $c.App -Password $c.AppPw
        (Invoke-Admin $sql).ExitCode | Should -Be 0
        (Invoke-Admin $sql).ExitCode | Should -Not -Be 0 -Because 'the second CREATE ROLE must fail'

        # The search text is sent in two halves, so this query never matches itself.
        function Measure-InServerLog {
            param([string]$Text)
            $half = [int]($Text.Length / 2)
            $query = "select (length(t) - length(replace(t, n, ''))) / length(n) from (select " +
                "encode(pg_read_binary_file(pg_current_logfile()), 'escape') as t, " +
                "'$($Text.Substring(0, $half))' || '$($Text.Substring($half))' as n) q;"
            $result = Invoke-Admin $query
            $result.ExitCode | Should -Be 0
            [int]$result.Out
        }
        for ($i = 0; $i -lt 20 -and (Measure-InServerLog $c.App) -eq 0; $i++) { Start-Sleep -Milliseconds 250 }
        Measure-InServerLog $c.App | Should -BeGreaterThan 0 -Because 'the failure itself is logged'
        Measure-InServerLog $c.AppPw | Should -Be 0 -Because 'RED: the server log must not hold the password'
    }

    It 'Setup_Only64BitDriverRegistered_ReportsMissingAndNotSuccess' -Tag 'US1-AC5' {
        $c = New-Case
        $r = Invoke-Setup $c (New-FakeOdbcRoot -Only64Bit)
        $r.Exit | Should -Be 11
        $r.Output | Should -Match 'WSA-SETUP-11'
        $r.Output | Should -Match '32-bit'
        $r.Output | Should -Match '18\.00\.0009'
        $r.Output | Should -Match '(?i)install'
        $r.Output | Should -Not -Match 'setup complete'
        Get-RoleState $c.App | Should -BeNullOrEmpty
    }

    It 'Setup_AdminPasswordWrong_ExitsAuthFailedWithoutLeakingAndCreatesNoRole' -Tag 'US1-AC1' {
        $c = New-Case
        $bad = [guid]::NewGuid().ToString('N')
        $r = Invoke-Setup $c (New-FakeOdbcRoot) -Env @{ WSA_PG_ADMIN_PASSWORD = $bad }
        $r.Exit | Should -Be 14
        $r.Output | Should -Match 'WSA-SETUP-14'
        $r.Output | Should -Match 'WSA_PG_ADMIN_PASSWORD'
        $r.Output.Contains($bad) | Should -BeFalse
        Get-RoleState $c.App | Should -BeNullOrEmpty
    }

    It 'Setup_PortClosed_ExitsServiceOrPortUnavailable' -Tag 'US1-AC1' {
        $c = New-Case
        $r = Invoke-Setup $c (New-FakeOdbcRoot) -Env @{ WSA_PG_PORT = '1' }
        $r.Exit | Should -Be 13
        $r.Output | Should -Match 'WSA-SETUP-13'
        Get-RoleState $c.App | Should -BeNullOrEmpty
    }

    It 'Setup_ConfigPathUnwritable_ExitsOtherFailureRedacted' -Tag 'US1-AC2' {
        $c = New-Case
        $blocker = Join-Path $c.Dir 'blocker'
        Set-Content -LiteralPath $blocker -Value 'file'
        $r = Invoke-Setup $c (New-FakeOdbcRoot) -ConfigPath (Join-Path $blocker 'config.json')
        $r.Exit | Should -Be 1
        $r.Output | Should -Match 'WSA-SETUP-1:'
        $r.Output.Contains($c.AppPw) | Should -BeFalse
        $r.Output.Contains($env:WSA_PG_ADMIN_PASSWORD) | Should -BeFalse
    }
}
