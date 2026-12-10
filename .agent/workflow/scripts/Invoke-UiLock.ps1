<#
.SYNOPSIS
  Runs a command while holding the machine-wide desktop UI lock, so only one FlaUI / desktop UI run happens at a time
  across parallel feature workflows. The lock is an exclusively opened file under %ProgramData%\wsa; it is released
  when the command finishes or the process dies.
  -Command is a string of PowerShell (so it works with `pwsh -File`); it runs in this process, in the current directory.
.EXAMPLE
  pwsh -File .agent/workflow/scripts/Invoke-UiLock.ps1 -Owner WSA-09 -Command "& build/build.ps1 -Configuration Debug -Test -Filter 'TestCategory=UI'"
  pwsh -File .agent/workflow/scripts/Invoke-UiLock.ps1 -Status
#>
[CmdletBinding(DefaultParameterSetName = 'Run')]
param(
    [Parameter(ParameterSetName = 'Run', Mandatory)][string]$Command,
    [Parameter(ParameterSetName = 'Run')][string]$Owner = $env:USERNAME,
    [Parameter(ParameterSetName = 'Run')][int]$TimeoutMinutes = 0,
    [Parameter(ParameterSetName = 'Status', Mandatory)][switch]$Status
)
#Requires -Version 7.2
Import-Module (Join-Path $PSScriptRoot 'WorkflowLib.psm1') -Force
$ErrorActionPreference = 'Stop'

$dir = Join-Path $env:ProgramData 'wsa'
New-Item -ItemType Directory -Force -Path $dir | Out-Null
$lockPath = Join-Path $dir 'desktop-ui.lock'
$infoPath = Join-Path $dir 'desktop-ui.owner.json'

if ($Status) {
    $held = $false
    try { $s = [System.IO.File]::Open($lockPath, 'OpenOrCreate', 'ReadWrite', 'None'); $s.Dispose() } catch { $held = $true }
    $owner = if (Test-Path $infoPath) { Get-Content $infoPath -Raw | ConvertFrom-Json } else { $null }
    [ordered]@{ held = $held; owner = $(if ($held) { $owner } else { $null }) } | Out-WfJson
    return
}

if ($TimeoutMinutes -le 0) { $TimeoutMinutes = (Get-WfConfig).ui_lock.timeout_minutes }
$deadline = (Get-Date).AddMinutes($TimeoutMinutes)
$stream = $null
while (-not $stream) {
    try { $stream = [System.IO.File]::Open($lockPath, 'OpenOrCreate', 'ReadWrite', 'None') }
    catch {
        if ((Get-Date) -gt $deadline) {
            $who = if (Test-Path $infoPath) { Get-Content $infoPath -Raw } else { 'unknown' }
            throw "Desktop UI lock not acquired within $TimeoutMinutes min. Holder: $who"
        }
        Write-Host 'Desktop UI lock busy; waiting...'
        Start-Sleep -Seconds 15
    }
}
try {
    [ordered]@{ owner = $Owner; pid = $PID; since = Get-UtcStamp; cwd = (Get-Location).Path } | ConvertTo-Json | Set-Content $infoPath -Encoding utf8NoBOM
    $global:LASTEXITCODE = 0
    & ([scriptblock]::Create($Command))
    $code = $global:LASTEXITCODE
    if ($code) { exit $code }
} finally {
    Remove-Item $infoPath -ErrorAction SilentlyContinue
    $stream.Dispose()
}
