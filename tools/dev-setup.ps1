<#
.SYNOPSIS
  Readies a machine for the Workshop database side: PostgreSQL 18, the 32-bit psqlODBC driver,
  the two application roles, the wsa_proof database and a secret-free per-user config file. Idempotent; never drops
  anything.
.NOTES
  Exit codes (contract config-and-env.md): 0 ok, 10 missing variable, 11 32-bit driver missing,
  12 PostgreSQL 18 absent, 13 service stopped or port closed, 14 admin authentication failed, 1 other.
  Secrets come from the environment or the git-ignored .env next to the tools folder, never from arguments.
#>
#Requires -Version 7.2
[CmdletBinding()]
param(
    [string]$ConfigPath = (Join-Path ([string]$env:LOCALAPPDATA) 'WorkshopAccounting\config.json'),
    [string]$AppRole = 'workshop_app',
    [string]$ProvisionerRole = 'workshop_provisioner',
    [string]$OdbcRoot = 'HKLM:\SOFTWARE\WOW6432Node\ODBC\ODBCINST.INI',
    [switch]$InstallDriver,
    [string]$LogPath,
    # Test-only: stands in for the driver DLL file version when the registry root is a fake hive.
    [string]$DriverVersionOverride,
    # Test-only: stands in for the proof database initializer so that throw-away roles never reach wsa_proof.
    [string]$ProofScript = (Join-Path (Split-Path -Parent $PSScriptRoot) 'db\proof\Initialize-ProofDb.ps1')
)

Set-StrictMode -Version 3.0
$ErrorActionPreference = 'Stop'

$script:LogFile = $null
$script:Secrets = New-Object System.Collections.Generic.List[string]

function Add-Secret {
    param([string]$Value)
    if (-not [string]::IsNullOrEmpty($Value)) {
        $script:Secrets.Add($Value)
        $script:Secrets.Add($Value.Replace("'", "''"))
    }
}

function Protect-Text {
    param([string]$Text)
    if ($null -eq $Text) { return '' }
    foreach ($s in ($script:Secrets | Sort-Object Length -Descending)) {
        $Text = $Text.Replace($s, '***')
    }
    return $Text
}

function Write-SetupLog {
    param([string]$Message)
    $line = Protect-Text $Message
    Write-Host $line
    if ($script:LogFile) {
        Add-Content -LiteralPath $script:LogFile -Value $line -Encoding utf8NoBOM
    }
}

function Stop-Setup {
    param([int]$Code, [string]$Message)
    Write-SetupLog $Message
    exit $Code
}

function Import-DotEnv {
    # Loads NAME=value lines for names not already set in the process environment. Prints nothing.
    param([string]$Path)
    if (-not (Test-Path -LiteralPath $Path -PathType Leaf)) { return }
    foreach ($raw in [System.IO.File]::ReadAllLines($Path)) {
        $line = $raw.Trim()
        if ($line.Length -eq 0 -or $line.StartsWith('#')) { continue }
        $eq = $line.IndexOf('=')
        if ($eq -lt 1) { continue }
        $name = $line.Substring(0, $eq).Trim()
        $value = $line.Substring($eq + 1).Trim()
        if ($value.Length -ge 2 -and (($value.StartsWith('"') -and $value.EndsWith('"')) -or ($value.StartsWith("'") -and $value.EndsWith("'")))) {
            $value = $value.Substring(1, $value.Length - 2)
        }
        if ([string]::IsNullOrEmpty([Environment]::GetEnvironmentVariable($name))) {
            [Environment]::SetEnvironmentVariable($name, $value)
        }
    }
}

function Get-Pin {
    param([string]$VersionsProps, [string]$Name)
    $xml = [xml](Get-Content -LiteralPath $VersionsProps -Raw)
    $node = $xml.SelectSingleNode("//$Name")
    if ($null -eq $node -or [string]::IsNullOrWhiteSpace($node.InnerText)) {
        throw "Pin '$Name' not found in $VersionsProps"
    }
    return $node.InnerText.Trim()
}

function Find-Psql {
    param([string]$Major)
    $cmd = Get-Command psql.exe -ErrorAction SilentlyContinue
    if ($cmd) { return $cmd.Source }
    foreach ($base in @($env:ProgramFiles, ${env:ProgramFiles(x86)})) {
        if ([string]::IsNullOrEmpty($base)) { continue }
        $p = Join-Path $base "PostgreSQL\$Major\bin\psql.exe"
        if (Test-Path -LiteralPath $p) { return $p }
    }
    return $null
}

function ConvertTo-LibpqText {
    # libpq reads PGPASSWORD through the ANSI C runtime, while the app drivers send a password as UTF-8. Reading
    # the UTF-8 bytes as ANSI text makes libpq receive exactly those bytes; ASCII text is unchanged.
    param([string]$Value)
    $ansi = [int](Get-ItemPropertyValue -LiteralPath 'HKLM:\SYSTEM\CurrentControlSet\Control\Nls\CodePage' -Name 'ACP')
    return [System.Text.Encoding]::GetEncoding($ansi).GetString([System.Text.Encoding]::UTF8.GetBytes($Value))
}

function Invoke-Psql {
    # Password travels in the child environment only; the SQL travels on stdin, never on the command line.
    param([string]$Psql, [string]$PgHost, [int]$Port, [string]$Role, [string]$Password, [string]$Sql)
    $psi = New-Object System.Diagnostics.ProcessStartInfo
    $psi.FileName = $Psql
    foreach ($a in @('-X', '-w', '-q', '-v', 'ON_ERROR_STOP=1', '-h', $PgHost, '-p', "$Port", '-U', $Role, '-d', 'postgres', '-t', '-A', '-f', '-')) {
        $psi.ArgumentList.Add($a)
    }
    $psi.Environment['PGPASSWORD'] = ConvertTo-LibpqText $Password
    $psi.Environment['PGCONNECT_TIMEOUT'] = '5'
    $psi.Environment['PGCLIENTENCODING'] = 'UTF8'
    $psi.RedirectStandardInput = $true
    $psi.RedirectStandardOutput = $true
    $psi.RedirectStandardError = $true
    $psi.UseShellExecute = $false
    $psi.CreateNoWindow = $true
    # PGCLIENTENCODING says UTF8, so the pipes must not use the console code page.
    $utf8 = New-Object System.Text.UTF8Encoding($false)
    $psi.StandardInputEncoding = $utf8
    $psi.StandardOutputEncoding = $utf8
    $psi.StandardErrorEncoding = $utf8
    $proc = [System.Diagnostics.Process]::Start($psi)
    $proc.StandardInput.Write($Sql)
    $proc.StandardInput.Close()
    $outTask = $proc.StandardOutput.ReadToEndAsync()
    $errTask = $proc.StandardError.ReadToEndAsync()
    $proc.WaitForExit()
    return [pscustomobject]@{ ExitCode = $proc.ExitCode; Out = $outTask.Result.Trim(); Err = $errTask.Result.Trim() }
}

function Get-CreateRoleSql {
    param([string]$Role, [string]$Password)
    $lit = "'" + $Password.Replace("'", "''") + "'"
    # Session settings only: the server must not write this statement, with its password, to its log.
    return "SET log_statement = 'none';`n" +
        "SET log_min_error_statement = 'panic';`n" +
        "SET log_min_duration_statement = -1;`n" +
        "CREATE ROLE `"$Role`" LOGIN CREATEDB PASSWORD $lit;"
}

function Test-TcpPort {
    param([string]$PgHost, [int]$Port, [int]$TimeoutMs = 3000)
    $client = New-Object System.Net.Sockets.TcpClient
    try {
        $task = $client.ConnectAsync($PgHost, $Port)
        return ($task.Wait($TimeoutMs) -and $client.Connected)
    } catch {
        return $false
    } finally {
        $client.Dispose()
    }
}

function Get-OdbcDriverState {
    # Returns @{ State = 'ok'|'missing'|'wrongversion'; Found = <version text> } for the driver in the given registry root.
    param([string]$Root, [string]$Name, [string]$Pinned, [string]$VersionOverride)
    $drivers = Join-Path $Root 'ODBC Drivers'
    if (-not (Test-Path -LiteralPath $drivers)) { return @{ State = 'missing'; Found = '' } }
    $listed = (Get-ItemProperty -LiteralPath $drivers).PSObject.Properties[$Name]
    if ($null -eq $listed -or $listed.Value -ne 'Installed') { return @{ State = 'missing'; Found = '' } }
    $key = Join-Path $Root $Name
    if (-not (Test-Path -LiteralPath $key)) { return @{ State = 'missing'; Found = '' } }
    $dllProp = (Get-ItemProperty -LiteralPath $key).PSObject.Properties['Driver']
    if ($null -eq $dllProp -or -not (Test-Path -LiteralPath $dllProp.Value -PathType Leaf)) { return @{ State = 'missing'; Found = '' } }
    $found = if ($VersionOverride) { $VersionOverride } else { (Get-Item -LiteralPath $dllProp.Value).VersionInfo.FileVersion }
    $want = @($Pinned.Split('.') | ForEach-Object { [int]$_ })
    $have = @([regex]::Matches([string]$found, '\d+') | ForEach-Object { [int]$_.Value })
    # psqlODBC 18.00.0009 ships as file version 18.0.0.9 (major, minor, 0, release).
    $ok = $have.Count -ge 3 -and $have[0] -eq $want[0] -and $have[1] -eq $want[1] -and $have[$have.Count - 1] -eq $want[2]
    if ($ok) { return @{ State = 'ok'; Found = $found } }
    return @{ State = 'wrongversion'; Found = $found }
}

# Dot-sourcing (tests) only defines the functions above.
if ($MyInvocation.InvocationName -eq '.') { return }

$repoRoot = Split-Path -Parent $PSScriptRoot
if ($LogPath) {
    $logDir = Split-Path -Parent $LogPath
    if ($logDir -and -not (Test-Path -LiteralPath $logDir)) { New-Item -ItemType Directory -Path $logDir -Force | Out-Null }
    $script:LogFile = $LogPath
    Set-Content -LiteralPath $LogPath -Value @() -Encoding utf8NoBOM
}

try {
    # Step 1: variables (exit 10), before anything is created.
    Import-DotEnv -Path (Join-Path $repoRoot '.env')
    foreach ($n in @('WSA_APP_PASSWORD', 'WSA_PROVISIONER_PASSWORD', 'WSA_PG_ADMIN_PASSWORD')) {
        Add-Secret ([Environment]::GetEnvironmentVariable($n))
    }
    # A value left at the .env.example placeholder is published, so it counts as missing.
    $missing = @('WSA_PROVISIONER_PASSWORD', 'WSA_APP_PASSWORD', 'WSA_PG_ADMIN_PASSWORD') |
        Where-Object { [Environment]::GetEnvironmentVariable($_) -cin @($null, '', 'change-me') }
    if ($missing) {
        Stop-Setup 10 ("WSA-SETUP-10: missing variable(s): {0}. Copy .env.example to .env and replace each placeholder, or set them in the environment. No role was created." -f ($missing -join ', '))
    }
    $appPassword = $env:WSA_APP_PASSWORD
    $provPassword = $env:WSA_PROVISIONER_PASSWORD
    $adminPassword = $env:WSA_PG_ADMIN_PASSWORD
    $adminRole = if ($env:WSA_PG_ADMIN_ROLE) { $env:WSA_PG_ADMIN_ROLE } else { 'postgres' }
    $pgHost = if ($env:WSA_PG_HOST) { $env:WSA_PG_HOST } else { 'localhost' }
    $pgPort = if ($env:WSA_PG_PORT) { [int]$env:WSA_PG_PORT } else { 5432 }
    $catalogDb = if ($env:WSA_CATALOG_DB) { $env:WSA_CATALOG_DB } else { 'wsa_catalog' }

    foreach ($r in @($AppRole, $ProvisionerRole, $adminRole)) {
        if ($r -cnotmatch '^[a-z][a-z0-9_]{0,62}$') { throw "Role name '$r' is not a lowercase identifier of 1 to 63 characters." }
    }

    # Both values are written into config.json, and the host also goes into connection strings.
    if ($pgHost -notmatch '^[A-Za-z0-9_.:%-]+\z') {
        Stop-Setup 1 'WSA-SETUP-1: WSA_PG_HOST is not a host name or IP address: use letters, digits and . - _ : % only. Nothing was changed.'
    }
    if ($catalogDb -cnotmatch '^[a-z0-9_]{1,63}\z') {
        Stop-Setup 1 'WSA-SETUP-1: WSA_CATALOG_DB is not a database name: use 1 to 63 characters of a-z, 0-9 and _. Nothing was changed.'
    }

    $props = Join-Path $repoRoot 'build\versions.props'
    $pgMajor = Get-Pin $props 'PostgreSqlMajorVersion'
    $odbcPin = Get-Pin $props 'PsqlOdbcVersion'
    $odbcName = if ($env:WSA_ODBC_DRIVER) { $env:WSA_ODBC_DRIVER } else { Get-Pin $props 'PsqlOdbcDriverName' }

    # Step 2: 32-bit driver (exit 11).
    $drv = Get-OdbcDriverState -Root $OdbcRoot -Name $odbcName -Pinned $odbcPin -VersionOverride $DriverVersionOverride
    if ($drv.State -ne 'ok') {
        $hint = "Install the 32-bit (x86) psqlODBC $odbcPin Unicode driver ('$odbcName') from the pinned installer listed in docs/dependencies.md, then re-run. A 64-bit driver is not accepted."
        if ($InstallDriver) { $hint += ' -InstallDriver: no installer is bundled, so nothing was installed.' }
        $found = if ($drv.State -eq 'wrongversion') { " Found version $($drv.Found)." } else { '' }
        Stop-Setup 11 "WSA-SETUP-11: 32-bit driver '$odbcName' at version $odbcPin is missing in the 32-bit ODBC view ($OdbcRoot).$found $hint"
    }
    Write-SetupLog "WSA-SETUP-OK: driver '$odbcName' $odbcPin (32-bit view): already present"

    # Step 3: PostgreSQL 18 present (exit 12).
    $psql = Find-Psql -Major $pgMajor
    if (-not $psql) {
        Stop-Setup 12 "WSA-SETUP-12: PostgreSQL $pgMajor client tools (psql.exe) were not found. Install PostgreSQL $pgMajor from the pinned installer listed in docs/dependencies.md, then re-run."
    }

    # Step 4: service and port (exit 13); one Start-Service attempt.
    $isLocal = $pgHost -in @('localhost', '127.0.0.1', '::1')
    if (-not (Test-TcpPort -PgHost $pgHost -Port $pgPort)) {
        $svc = $null
        if ($isLocal) { $svc = Get-Service -Name "postgresql*$pgMajor*" -ErrorAction SilentlyContinue | Select-Object -First 1 }
        if ($svc -and $svc.Status -ne 'Running') {
            try {
                Start-Service -InputObject $svc
                $svc.WaitForStatus('Running', [TimeSpan]::FromSeconds(30))
            } catch {
                Write-SetupLog ("WSA-SETUP: Start-Service failed: {0}" -f $_.Exception.Message)
            }
            for ($i = 0; $i -lt 15 -and -not (Test-TcpPort -PgHost $pgHost -Port $pgPort); $i++) { Start-Sleep -Seconds 1 }
        }
        if (-not (Test-TcpPort -PgHost $pgHost -Port $pgPort)) {
            Stop-Setup 13 "WSA-SETUP-13: PostgreSQL is not accepting connections on ${pgHost}:${pgPort} (service stopped or port closed). Start the PostgreSQL $pgMajor service or fix WSA_PG_HOST/WSA_PG_PORT, then re-run."
        }
    }

    # Step 5: admin login (exit 14) and server major version.
    $probe = Invoke-Psql -Psql $psql -PgHost $pgHost -Port $pgPort -Role $adminRole -Password $adminPassword -Sql "select current_setting('server_version_num');"
    if ($probe.ExitCode -ne 0) {
        $err = Protect-Text $probe.Err
        if ($err -match '28P01|password authentication failed|no password supplied|authentication failed') {
            Stop-Setup 14 "WSA-SETUP-14: authentication failed for admin role '$adminRole'. Check WSA_PG_ADMIN_PASSWORD (and WSA_PG_ADMIN_ROLE). No role was created."
        }
        if ($err -match 'could not connect|Connection refused|timeout expired') {
            Stop-Setup 13 "WSA-SETUP-13: PostgreSQL is not accepting connections on ${pgHost}:${pgPort}. $err"
        }
        Stop-Setup 1 "WSA-SETUP-1: admin probe failed: $err"
    }
    $versionNum = [int]$probe.Out
    if ([int]($versionNum / 10000) -ne [int]$pgMajor) {
        Stop-Setup 12 "WSA-SETUP-12: the server on ${pgHost}:${pgPort} reports version number $versionNum, not PostgreSQL $pgMajor. Install PostgreSQL $pgMajor or point WSA_PG_PORT at it."
    }
    Write-SetupLog "WSA-SETUP-OK: PostgreSQL ${pgMajor} on ${pgHost}:${pgPort}: already present"

    # Step 6: roles. State comes from pg_roles; an existing role is never recreated or given a new password.
    foreach ($spec in @(@($AppRole, $appPassword, 'WSA_APP_PASSWORD'), @($ProvisionerRole, $provPassword, 'WSA_PROVISIONER_PASSWORD'))) {
        $role = $spec[0]
        $pw = $spec[1]
        $variable = $spec[2]
        $q = Invoke-Psql -Psql $psql -PgHost $pgHost -Port $pgPort -Role $adminRole -Password $adminPassword `
            -Sql "select rolcanlogin::int || ',' || rolcreatedb::int from pg_roles where rolname = '$role';"
        if ($q.ExitCode -ne 0) { throw "Role probe failed: $(Protect-Text $q.Err)" }
        if ([string]::IsNullOrEmpty($q.Out)) {
            $c = Invoke-Psql -Psql $psql -PgHost $pgHost -Port $pgPort -Role $adminRole -Password $adminPassword `
                -Sql (Get-CreateRoleSql -Role $role -Password $pw)
            if ($c.ExitCode -ne 0) { throw "CREATE ROLE $role failed: $(Protect-Text $c.Err)" }
            Write-SetupLog "WSA-SETUP-OK: role '$role': created"
        } else {
            $state = 'already present'
            if ($q.Out -ne '1,1') {
                $a = Invoke-Psql -Psql $psql -PgHost $pgHost -Port $pgPort -Role $adminRole -Password $adminPassword `
                    -Sql "ALTER ROLE `"$role`" LOGIN CREATEDB;"
                if ($a.ExitCode -ne 0) { throw "ALTER ROLE $role failed: $(Protect-Text $a.Err)" }
                $state = 'present, login and create-database rights repaired'
            }
            # A login only: it tells whether the supplied password is the role's one and changes nothing.
            $login = Invoke-Psql -Psql $psql -PgHost $pgHost -Port $pgPort -Role $role -Password $pw -Sql 'select 1;'
            if ($login.ExitCode -ne 0) {
                Stop-Setup 1 "WSA-SETUP-1: role '$role' exists but cannot log in with the password in $variable. Setup never changes the password of an existing role: correct the variable, or change the password yourself. $($login.Err)"
            }
            Write-SetupLog "WSA-SETUP-OK: role '$role': $state"
        }
    }

    # Step 7: the proof database the integration run reads. Its initializer is repeatable and redacts its own output.
    & pwsh -NoProfile -NonInteractive -File $ProofScript -ProvisionerRole $ProvisionerRole -AppRole $AppRole 2>&1 |
        ForEach-Object { Write-SetupLog "$_" }
    if ($LASTEXITCODE -ne 0) {
        Stop-Setup 1 "WSA-SETUP-1: the proof database step failed (exit code $LASTEXITCODE); see the lines above. No config was written."
    }
    Write-SetupLog 'WSA-SETUP-OK: proof database: ready'

    # Step 8: config last, atomically, only when the content differs.
    $json = {
        param($v) ConvertTo-Json -InputObject $v -Compress
    }
    $content = "{`n" +
        "  `"schemaVersion`": 1,`n" +
        "  `"host`": $(& $json $pgHost),`n" +
        "  `"port`": $pgPort,`n" +
        "  `"appRole`": $(& $json $AppRole),`n" +
        "  `"provisioningRole`": $(& $json $ProvisionerRole),`n" +
        "  `"catalogDatabase`": $(& $json $catalogDb),`n" +
        "  `"odbcDriver`": $(& $json $odbcName)`n" +
        "}`n"
    $utf8 = New-Object System.Text.UTF8Encoding($false)
    $existing = if (Test-Path -LiteralPath $ConfigPath -PathType Leaf) { [System.IO.File]::ReadAllText($ConfigPath, $utf8) } else { $null }
    if ($existing -ceq $content) {
        Write-SetupLog "WSA-SETUP-OK: config '$ConfigPath': already present"
    } else {
        $dir = Split-Path -Parent $ConfigPath
        if (-not (Test-Path -LiteralPath $dir)) { New-Item -ItemType Directory -Path $dir -Force | Out-Null }
        $tmp = Join-Path $dir ("config.{0}.tmp" -f [guid]::NewGuid().ToString('N'))
        try {
            [System.IO.File]::WriteAllText($tmp, $content, $utf8)
            Move-Item -LiteralPath $tmp -Destination $ConfigPath -Force
        } finally {
            if (Test-Path -LiteralPath $tmp) { Remove-Item -LiteralPath $tmp -Force -ErrorAction SilentlyContinue }
        }
        Write-SetupLog "WSA-SETUP-OK: config '$ConfigPath': created"
    }

    Write-SetupLog 'WSA-SETUP-OK: setup complete'
    exit 0
} catch {
    Write-SetupLog ("WSA-SETUP-1: {0}: {1}" -f $_.Exception.GetType().Name, $_.Exception.Message)
    exit 1
}
