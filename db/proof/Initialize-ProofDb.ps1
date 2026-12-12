<#
.SYNOPSIS
  Creates the standalone wsa_proof database when absent, applies proof.sql and grants the application role
  connect and select. Repeatable; never drops a database. -DatabaseName accepts wsa_proof or
  wsa_proof_<suffix> only.
.NOTES
  Exit codes: 0 ok, 10 missing variable, 12 psql not found, 1 any other failure.
  The password comes from the environment or the git-ignored .env, never from an argument.
#>
#Requires -Version 7.2
[CmdletBinding()]
param(
    [string]$DatabaseName = 'wsa_proof',
    [string]$ProvisionerRole = 'workshop_provisioner',
    [string]$AppRole = 'workshop_app',
    [string]$LogPath
)

# Dot-sourcing dev-setup.ps1 re-declares its own parameters in this scope, so keep ours first.
$options = @{ Database = $DatabaseName; Provisioner = $ProvisionerRole; App = $AppRole; Log = $LogPath }
$repoRoot = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
. (Join-Path $repoRoot 'tools\dev-setup.ps1')

$database = $options.Database
if ($options.Log) {
    $logDir = Split-Path -Parent $options.Log
    if ($logDir -and -not (Test-Path -LiteralPath $logDir)) { New-Item -ItemType Directory -Path $logDir -Force | Out-Null }
    $script:LogFile = $options.Log
    Set-Content -LiteralPath $options.Log -Value @() -Encoding utf8NoBOM
}

try {
    # Checked before any connection: proof.sql deletes proof_row rows, so only the proof database names may
    # reach it. The pattern also keeps the quoted identifier below safe.
    if ($database -cnotmatch '^wsa_proof(_[a-z0-9_]+)?\z' -or $database.Length -gt 63) {
        Stop-Setup 1 "WSA-PROOF-1: database name '$database' is not allowed: use wsa_proof or wsa_proof_<suffix> (a-z, 0-9 and _, at most 63 characters)."
    }
    Import-DotEnv -Path (Join-Path $repoRoot '.env')
    foreach ($n in @('WSA_APP_PASSWORD', 'WSA_PROVISIONER_PASSWORD', 'WSA_PG_ADMIN_PASSWORD')) {
        Add-Secret ([Environment]::GetEnvironmentVariable($n))
    }
    if ([string]::IsNullOrEmpty($env:WSA_PROVISIONER_PASSWORD)) {
        Stop-Setup 10 'WSA-PROOF-10: missing variable WSA_PROVISIONER_PASSWORD. Copy .env.example to .env and set it, or set it in the environment.'
    }
    foreach ($r in @($options.Provisioner, $options.App)) {
        if ($r -notmatch '^[a-z][a-z0-9_]{0,62}$') { throw "Role name '$r' is not a lowercase identifier of 1 to 63 characters." }
    }

    $pgMajor = Get-Pin (Join-Path $repoRoot 'build\versions.props') 'PostgreSqlMajorVersion'
    $psql = Find-Psql -Major $pgMajor
    if (-not $psql) {
        Stop-Setup 12 "WSA-PROOF-12: PostgreSQL $pgMajor client tools (psql.exe) were not found. Run tools/dev-setup.ps1 first."
    }
    $server = @{
        Psql     = $psql
        PgHost   = if ($env:WSA_PG_HOST) { $env:WSA_PG_HOST } else { 'localhost' }
        Port     = if ($env:WSA_PG_PORT) { [int]$env:WSA_PG_PORT } else { 5432 }
        Role     = $options.Provisioner
        Password = $env:WSA_PROVISIONER_PASSWORD
    }

    $probe = "select 1 from pg_database where datname = '$database';"
    $found = Invoke-Psql @server -Sql $probe
    if ($found.ExitCode -ne 0) { throw "Database probe failed: $(Protect-Text $found.Err)" }
    if ([string]::IsNullOrEmpty($found.Out)) {
        # CREATE DATABASE cannot run inside a transaction; another run may create it between probe and create.
        $created = Invoke-Psql @server -Sql "CREATE DATABASE `"$database`";"
        if ($created.ExitCode -ne 0 -and (Invoke-Psql @server -Sql $probe).Out -ne '1') {
            throw "CREATE DATABASE $database failed: $(Protect-Text $created.Err)"
        }
        Write-SetupLog "WSA-PROOF-OK: database '$database': created"
    } else {
        Write-SetupLog "WSA-PROOF-OK: database '$database': already present"
    }

    $app = $options.App
    $sql = "\connect `"$database`"`n" +
        (Get-Content -LiteralPath (Join-Path $PSScriptRoot 'proof.sql') -Raw) + "`n" +
        "GRANT CONNECT ON DATABASE `"$database`" TO `"$app`";`n" +
        "GRANT USAGE ON SCHEMA public TO `"$app`";`n" +
        "GRANT SELECT ON public.proof_row TO `"$app`";`n" +
        "select id, label, amount, to_char(created, 'YYYY-MM-DD') from public.proof_row order by id;`n"
    $applied = Invoke-Psql @server -Sql $sql
    if ($applied.ExitCode -ne 0) { throw "proof.sql failed: $(Protect-Text $applied.Err)" }
    Write-SetupLog "WSA-PROOF-OK: proof.sql applied; role '$app' may connect and select"
    Write-SetupLog "WSA-PROOF-OK: proof_row content: $($applied.Out)"
    exit 0
} catch {
    Write-SetupLog ("WSA-PROOF-1: {0}: {1}" -f $_.Exception.GetType().Name, $_.Exception.Message)
    exit 1
}
