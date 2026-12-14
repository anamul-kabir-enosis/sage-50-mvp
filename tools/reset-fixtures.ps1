#Requires -Version 7.2
<#
.SYNOPSIS
Previews or resets the fixture databases that the company catalog lists.

.DESCRIPTION
Removes only databases that the catalog of the run lists and that pass the drop rule, then their catalog
entries. Without -Database every such entry is removed and nothing is asked. Exit codes: 0 done, 1 a reset
refused or failed for at least one database, 2 the run could not start. Dot-sourcing defines the drop rule only.

.EXAMPLE
pwsh -File tools/reset-fixtures.ps1 -WhatIf
#>
param(
    [switch]$WhatIf,
    [string]$Database,
    [string]$ProvisionerRole = 'workshop_provisioner'
)

# The WSA-05 drop rule: see tests/Fixtures/PgTestDatabase/DropPolicy.cs.
function Test-DropRule {
    param([string]$Name, [string]$Catalog)
    return $Name -cmatch '^[a-z0-9_]{1,63}\z' -and
        ($Name.StartsWith('wsa_c_', [StringComparison]::Ordinal) -or $Name.StartsWith('wsa_test_', [StringComparison]::Ordinal)) -and
        -not [string]::Equals($Name, $Catalog, [StringComparison]::Ordinal)
}

if ($MyInvocation.InvocationName -eq '.') { return }

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $false

function Write-Tag {
    param([string[]]$Field)
    $clean = foreach ($value in $Field) { $value -replace '\p{Cc}', '?' }
    [Console]::Out.WriteLine((@('WSA-RESET') + @($clean)) -join "`t")
}

function Get-Setting {
    param([string]$Name, [string]$Default)
    $value = [Environment]::GetEnvironmentVariable($Name)
    if ([string]::IsNullOrEmpty($value)) { return $Default }
    return $value
}

# The process environment first, else the git-ignored .env, read as Import-DotEnv in tools/dev-setup.ps1 does.
function Get-ProvisionerPassword {
    $value = [Environment]::GetEnvironmentVariable('WSA_PROVISIONER_PASSWORD')
    if (-not [string]::IsNullOrEmpty($value)) { return $value }
    $path = Join-Path (Split-Path -Parent $PSScriptRoot) '.env'
    if (Test-Path -LiteralPath $path -PathType Leaf) {
        foreach ($raw in [System.IO.File]::ReadAllLines($path)) {
            $line = $raw.Trim()
            $eq = $line.IndexOf('=')
            if ($line.StartsWith('#') -or $eq -lt 1 -or $line.Substring(0, $eq).Trim() -ne 'WSA_PROVISIONER_PASSWORD') { continue }
            $value = $line.Substring($eq + 1).Trim()
            if ($value.Length -ge 2 -and (($value.StartsWith('"') -and $value.EndsWith('"')) -or ($value.StartsWith("'") -and $value.EndsWith("'")))) {
                $value = $value.Substring(1, $value.Length - 2)
            }
            if ($value.Length -gt 0) { return $value }
        }
    }
    throw 'WSA_PROVISIONER_PASSWORD is set neither in the environment nor in .env.'
}

function ConvertTo-LibpqText {
    # libpq reads PGPASSWORD through the ANSI C runtime; see ConvertTo-LibpqText in tools/dev-setup.ps1.
    param([string]$Value)
    $ansi = [int](Get-ItemPropertyValue -LiteralPath 'HKLM:\SYSTEM\CurrentControlSet\Control\Nls\CodePage' -Name 'ACP')
    return [System.Text.Encoding]::GetEncoding($ansi).GetString([System.Text.Encoding]::UTF8.GetBytes($Value))
}

function Find-Psql {
    $command = Get-Command -Name 'psql' -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($command) { return $command.Source }
    foreach ($root in @($env:ProgramW6432, $env:ProgramFiles)) {
        if (-not $root) { continue }
        $candidate = Join-Path $root 'PostgreSQL\18\bin\psql.exe'
        if (Test-Path -LiteralPath $candidate -PathType Leaf) { return $candidate }
    }
    throw 'psql.exe was not found on PATH or under PostgreSQL\18\bin.'
}

# Returns the rows of the script; throws when psql does not exit with 0.
function Invoke-Psql {
    param([string]$TargetDatabase, [string]$Sql, [hashtable]$Variables = @{})
    $arguments = @('-X', '-w', '-q', '-t', '-A', '-v', 'ON_ERROR_STOP=1',
        '-h', $pgHost, '-p', $pgPort, '-U', $ProvisionerRole, '-d', $TargetDatabase)
    foreach ($key in $Variables.Keys) { $arguments += @('-v', "$key=$($Variables[$key])") }
    $lines = @($Sql | & $psql @arguments -f - 2>&1)
    if ($LASTEXITCODE -ne 0) {
        $message = (($lines | ForEach-Object { "$_".Trim() }) -join ' ').Trim()
        throw $message.Replace($password, '***')
    }
    return @($lines | Where-Object { $_ -isnot [System.Management.Automation.ErrorRecord] })
}

function Test-DatabaseExists {
    param([string]$Name)
    $count = Invoke-Psql -TargetDatabase 'postgres' -Sql "SELECT count(*) FROM pg_database WHERE datname = :'name';" -Variables @{ name = $Name }
    return "$count" -ne '0'
}

function Get-CatalogEntry {
    $sql = "SELECT encode(convert_to(code, 'UTF8'), 'hex') || ' ' || encode(convert_to(database_name, 'UTF8'), 'hex') " +
        "|| ' ' || encode(convert_to(status, 'UTF8'), 'hex') FROM company ORDER BY code, company_id;"
    foreach ($row in (Invoke-Psql -TargetDatabase $catalog -Sql $sql)) {
        if (-not $row) { continue }
        $values = @(foreach ($hex in "$row".Split(' ')) {
                [System.Text.Encoding]::UTF8.GetString([Convert]::FromHexString($hex))
            })
        [pscustomobject]@{ Code = $values[0]; DatabaseName = $values[1] }
    }
}

function Get-RefusalReason {
    param([string]$Name)
    if ([string]::Equals($Name, $catalog, [StringComparison]::Ordinal)) { return 'is the catalog' }
    if (-not (Test-DropRule -Name $Name -Catalog $catalog)) { return 'not a fixture name' }
    return $null
}

# Returns $true when the database is gone and its entry is deleted.
function Remove-Fixture {
    param([pscustomobject]$Entry)
    $name = $Entry.DatabaseName
    try {
        if (Test-DatabaseExists -Name $name) {
            # No FORCE: a database in use is reported, its sessions are not ended.
            $null = Invoke-Psql -TargetDatabase 'postgres' -Sql 'DROP DATABASE :"name";' -Variables @{ name = $name }
        }
        $null = Invoke-Psql -TargetDatabase $catalog -Sql "DELETE FROM company WHERE database_name = :'name';" -Variables @{ name = $name }
    }
    catch {
        Write-Tag 'FAILED', $name, $_.Exception.Message
        return $false
    }
    Write-Tag 'REMOVED', $name, $Entry.Code
    return $true
}

function Invoke-Reset {
    $limited = $script:PSBoundDatabase
    Write-Tag 'CATALOG', $catalog
    if ($catalog -cnotmatch '^[a-z0-9_]{1,63}\z') {
        Write-Tag 'ERROR', "Bad catalog name '$catalog'. Check WSA_CATALOG_DB: only a-z, 0-9 and _, at most 63 characters."
        return 2
    }

    try {
        $script:password = Get-ProvisionerPassword
        $script:psql = Find-Psql
        $env:PGPASSWORD = ConvertTo-LibpqText $password
        $env:PGCLIENTENCODING = 'UTF8'
        $env:PGCONNECT_TIMEOUT = '5'

        $state = $null
        if (-not (Test-DatabaseExists -Name $catalog)) {
            $state = "catalog database $catalog does not exist"
        }
        elseif ("$(Invoke-Psql -TargetDatabase $catalog -Sql "SELECT to_regclass('public.company') IS NULL;")" -eq 't') {
            $state = "catalog database $catalog has no company table"
        }
        else {
            $entries = @(Get-CatalogEntry)
        }
    }
    catch {
        Write-Tag 'ERROR', ("Cannot read catalog $catalog on server ${pgHost}:${pgPort}: $($_.Exception.Message.TrimEnd('.')). " +
            "Check that the server runs and that $ProvisionerRole may log in and has SELECT, DELETE on company.")
        return 2
    }

    $failedCode = if ($WhatIf) { 0 } else { 1 }
    if ($null -ne $state) {
        if ($limited) {
            $reason = Get-RefusalReason -Name $Database
            if ($reason) {
                Write-Tag 'REFUSED', $Database, $reason
                return $failedCode
            }
        }
        Write-Tag 'NOTHING', $state
        return 0
    }

    if ($limited) {
        $selected = @($entries | Where-Object { [string]::Equals($_.DatabaseName, $Database, [StringComparison]::Ordinal) })
        if ($selected.Count -eq 0) {
            $reason = Get-RefusalReason -Name $Database
            if (-not $reason) { $reason = 'not listed' }
            Write-Tag 'REFUSED', $Database, $reason
            return $failedCode
        }
        $entries = $selected
    }

    if ($entries.Count -eq 0) {
        Write-Tag 'NOTHING', "catalog $catalog lists no company"
        return 0
    }

    $code = 0
    foreach ($entry in $entries) {
        $reason = Get-RefusalReason -Name $entry.DatabaseName
        if ($reason) {
            Write-Tag 'REFUSED', $entry.DatabaseName, $reason
            $code = $failedCode
        }
        elseif ($WhatIf) {
            Write-Tag 'WOULD-REMOVE', $entry.DatabaseName, $entry.Code
        }
        elseif (-not (Remove-Fixture -Entry $entry)) {
            $code = 1
        }
    }
    return $code
}

$script:PSBoundDatabase = $PSBoundParameters.ContainsKey('Database')
$catalog = Get-Setting 'WSA_CATALOG_DB' 'wsa_catalog'
$pgHost = Get-Setting 'WSA_PG_HOST' 'localhost'
$pgPort = Get-Setting 'WSA_PG_PORT' '5432'
$saved = @{}
foreach ($name in 'PGPASSWORD', 'PGCLIENTENCODING', 'PGCONNECT_TIMEOUT') {
    $saved[$name] = [Environment]::GetEnvironmentVariable($name)
}
$encoding = [Console]::OutputEncoding
try {
    [Console]::OutputEncoding = [System.Text.UTF8Encoding]::new($false)
    $exitCode = Invoke-Reset
}
finally {
    foreach ($name in $saved.Keys) { [Environment]::SetEnvironmentVariable($name, $saved[$name]) }
    [Console]::OutputEncoding = $encoding
}
exit $exitCode
